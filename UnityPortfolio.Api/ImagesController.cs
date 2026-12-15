using SkiaSharp;
using Microsoft.AspNetCore.Mvc;
using UnityPortfolio.Infrastructure.Services;

namespace UnityPortfolio.Api.Controllers;

[ApiController]
[Route("api/images")]
public class ImagesController : ControllerBase
{
    private readonly GoogleDriveService _googleDriveService;

    public ImagesController(GoogleDriveService googleDriveService)
    {
        _googleDriveService = googleDriveService;
    }

    [HttpPost("upload")]
    [RequestSizeLimit(10_485_760)]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("File is empty.");

        if (!file.ContentType.StartsWith("image/"))
            return BadRequest("Only images are allowed.");

        using var inputStream = file.OpenReadStream();
        using var original = SKBitmap.Decode(inputStream);

        var scale = Math.Min(200.0f / original.Width, 200.0f / original.Height);
        var width = (int)(original.Width * scale);
        var height = (int)(original.Height * scale);

        using var resized = original.Resize(
            new SKImageInfo(width, height),
            SKFilterQuality.High);

        using var image = SKImage.FromBitmap(resized);
        using var data = image.Encode(SKEncodedImageFormat.Webp, 80);

        await using var stream = new MemoryStream();
        data.SaveTo(stream);
        stream.Position = 0;

        var fileId = await _googleDriveService.UploadFileAsync(
            stream,
            $"{Guid.NewGuid()}.webp",
            "image/webp");

        return Ok(new { FileId = fileId });
    }
}