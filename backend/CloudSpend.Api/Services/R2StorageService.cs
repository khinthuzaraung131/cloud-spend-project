using Amazon.S3;
using Amazon.S3.Model;

namespace CloudSpend.Api.Services;

public class R2StorageService
{
    private readonly IAmazonS3 _s3;
    private readonly string _bucket;

    public R2StorageService()
    {
        var accountId = Environment.GetEnvironmentVariable("R2_ACCOUNT_ID");
        var accessKey = Environment.GetEnvironmentVariable("R2_ACCESS_KEY_ID");
        var secret = Environment.GetEnvironmentVariable("R2_SECRET_ACCESS_KEY");
        _bucket = Environment.GetEnvironmentVariable("R2_BUCKET") ?? "";
        if (string.IsNullOrWhiteSpace(accountId) || string.IsNullOrWhiteSpace(accessKey) ||
            string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(_bucket))
            throw new InvalidOperationException("Configure R2_ACCOUNT_ID, R2_ACCESS_KEY_ID, R2_SECRET_ACCESS_KEY and R2_BUCKET.");

        var config = new AmazonS3Config
        {
            ServiceURL = $"https://{accountId}.r2.cloudflarestorage.com",
            ForcePathStyle = true,
            AuthenticationRegion = "auto"   // R2 uses the "auto" region when signing
        };
        _s3 = new AmazonS3Client(accessKey, secret, config);
    }

    /// <summary>Creates a new random object key. The API never touches the file bytes.</summary>
    public static string NewKey(string originalName)
        => $"{Guid.NewGuid():N}{Path.GetExtension(originalName).ToLowerInvariant()}";

    /// <summary>Short-lived URL the browser uses to PUT the file straight into R2.</summary>
    public string GetUploadUrl(string key, string contentType)
        => _s3.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = _bucket,
            Key = key,
            Verb = HttpVerb.PUT,
            ContentType = contentType,
            Protocol = Protocol.HTTPS,
            Expires = DateTime.UtcNow.AddMinutes(5)
        });

    /// <summary>Short-lived URL for viewing a private receipt.</summary>
    public Task<string> GetSignedUrlAsync(string key)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _bucket, Key = key, Protocol = Protocol.HTTPS, Expires = DateTime.UtcNow.AddMinutes(15)
        };
        return Task.FromResult(_s3.GetPreSignedURL(request));
    }

    public Task DeleteAsync(string key) => _s3.DeleteObjectAsync(_bucket, key);
}
