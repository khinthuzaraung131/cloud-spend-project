using CloudSpend.Api.Data;
using CloudSpend.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Render (and most PaaS hosts) inject the port to listen on as $PORT.
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddControllers();


var dbUrl = Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? builder.Configuration.GetConnectionString("Database");
if (string.IsNullOrWhiteSpace(dbUrl))
    throw new InvalidOperationException("Set DATABASE_URL environment variable.");

var connectionString = DbConnectionString.Parse(dbUrl);
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddSingleton<R2StorageService>();

var frontendOrigins = (Environment.GetEnvironmentVariable("FRONTEND_ORIGIN") ?? "https://your-project.pages.dev")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(frontendOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

app.UseCors("Frontend");

app.MapGet("/", () => Results.Ok(new { name = "CloudSpend API", status = "ok" }));

// Used by the CI/CD smoke test and by Render's health check.
async Task<IResult> HealthHandler(AppDbContext db) =>
    await db.Database.CanConnectAsync()
        ? Results.Ok(new { status = "ok", database = "connected" })
        : Results.Json(new { status = "unhealthy", database = "disconnected" }, statusCode: 503);

app.MapGet("/health", HealthHandler);
app.MapGet("/healthz", HealthHandler);

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}
app.Lifetime.ApplicationStopping.Register(() => Npgsql.NpgsqlConnection.ClearAllPools());
app.Run();

static class DbConnectionString
{
    public static string Parse(string value)
    {
        // Accept a PostgreSQL URI or a conventional Npgsql connection string.
        if (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return value;

        var uri = new Uri(value);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "",
            Database = uri.AbsolutePath.TrimStart('/'),
            SslMode = Npgsql.SslMode.Require,
            Pooling = true,
            MaxPoolSize = 5,
            Timeout = 15,
            CommandTimeout = 30,
        };
        if (uri.Query.Contains("sslmode=verify-full", StringComparison.OrdinalIgnoreCase))
            builder.SslMode = Npgsql.SslMode.VerifyFull;
        return builder.ConnectionString;
    }
}
