using CloudSpend.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloudSpend.Api.Controllers;

public record PresignRequest(string FileName, string ContentType, long Size);

[ApiController]
[Route("api/receipts")]
public class ReceiptsController(R2StorageService storage) : ControllerBase
{
    private const long MaxBytes = 10_000_000;
    private static readonly string[] Allowed = ["image/jpeg", "image/png", "image/webp", "application/pdf"];

    // Step 1: browser asks for permission to upload. Only a small JSON body reaches the API;
    // the file itself goes browser -> R2 directly, so the container never buffers it or writes to disk.
    [HttpPost("presign")]
    public IActionResult Presign(PresignRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.FileName) || req.Size <= 0) return BadRequest("Choose a file.");
        if (req.Size > MaxBytes) return BadRequest("Maximum file size is 10 MB.");
        if (!Allowed.Contains(req.ContentType)) return BadRequest("Only JPEG, PNG, WebP or PDF files are allowed.");

        var key = R2StorageService.NewKey(req.FileName);
        var uploadUrl = storage.GetUploadUrl(key, req.ContentType);
        return Ok(new { key, uploadUrl, contentType = req.ContentType });
    }

    [HttpGet("{key}")]
    public async Task<IActionResult> GetUrl(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Contains('/') || key.Contains("..")) return BadRequest();
        return Ok(new { url = await storage.GetSignedUrlAsync(key) });
    }
}
