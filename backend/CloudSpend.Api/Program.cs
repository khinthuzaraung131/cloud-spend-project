using CloudSpend.Api.Data;
using CloudSpend.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Render (and most PaaS hosts) inject the port to listen on as $PORT.
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddControllers();

// Swagger is off by default; set ENABLE_SWAGGER=true on Render only while debugging.
var enableSwagger = string.Equals(Environment.GetEnvironmentVariable("ENABLE_SWAGGER"), "true", StringComparison.OrdinalIgnoreCase);
if (enableSwagger)
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
}

var dbUrl = Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? builder.Configuration.GetConnectionString("Database");
if (string.IsNullOrWhiteSpace(dbUrl))
    throw new InvalidOperationException("Set DATABASE_URL environment variable.");

var connectionString = DbConnectionString.Parse(dbUrl);
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddSingleton<R2StorageService>();

var frontendOrigin = Environment.GetEnvironmentVariable("FRONTEND_ORIGIN")
                    ?? "https://your-project.pages.dev";
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(frontendOrigin)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

app.UseCors("Frontend");
if (enableSwagger)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => Results.Ok(new { name = "CloudSpend API", status = "ok" }));

// Used by the CI/CD smoke test and by Render's health check.
app.MapGet("/health", async (AppDbContext db) =>
    await db.Database.CanConnectAsync()
        ? Results.Ok(new { status = "healthy", database = "up" })
        : Results.Json(new { status = "unhealthy", database = "down" }, statusCode: 503));

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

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
            MaxPoolSize = 5
        };
        if (uri.Query.Contains("sslmode=verify-full", StringComparison.OrdinalIgnoreCase))
            builder.SslMode = Npgsql.SslMode.VerifyFull;
        return builder.ConnectionString;
    }
}
