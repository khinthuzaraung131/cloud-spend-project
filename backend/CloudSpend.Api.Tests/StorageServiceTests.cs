using CloudSpend.Api.Services;
using Xunit;

namespace CloudSpend.Api.Tests;

public class StorageServiceTests
{
    [Fact]
    public void NewKey_KeepsLowercaseExtension()
    {
        var key = R2StorageService.NewKey("Receipt.PNG");
        Assert.EndsWith(".png", key);
    }

    [Fact]
    public void NewKey_IsUniqueForEachCall()
    {
        var a = R2StorageService.NewKey("a.jpg");
        var b = R2StorageService.NewKey("a.jpg");
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void NewKey_DoesNotLeakOriginalFileName()
    {
        var key = R2StorageService.NewKey("my-secret-lunch.jpg");
        Assert.DoesNotContain("lunch", key);
    }

    [Fact]
    public void Constructor_Throws_WhenStorageSettingsAreMissing()
    {
        foreach (var name in new[] { "S3_ENDPOINT", "S3_ACCESS_KEY_ID", "S3_SECRET_ACCESS_KEY", "S3_BUCKET" })
            Environment.SetEnvironmentVariable(name, null);

        Assert.Throws<InvalidOperationException>(() => new R2StorageService());
    }
}
