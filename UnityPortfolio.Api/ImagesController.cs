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
        try
        {
            if (file == null || file.Length == 0)
                return BadRequest("File is empty.");

            if (!file.ContentType.StartsWith("image/"))
                return BadRequest("Only images are allowed.");

            await using var fileStream = file.OpenReadStream();

            using var original = SKBitmap.Decode(fileStream);

            if (original == null)
                return BadRequest("Unable to decode image.");

            var scale = Math.Min(
                200.0f / original.Width,
                200.0f / original.Height);

            var width = Math.Max(1, (int)(original.Width * scale));
            var height = Math.Max(1, (int)(original.Height * scale));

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
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);

            return StatusCode(500, new
            {
                Error = exception.Message,
                ExceptionType = exception.GetType().FullName,
                StackTrace = exception.StackTrace
            });
        }
    }
    
    [HttpPost("upload-contact-icon")]
    [RequestSizeLimit(10_485_760)]
    public async Task<IActionResult> UploadContactIcon(
        IFormFile file,
        [FromForm] string contactName)
    {
        try
        {
            if (file == null || file.Length == 0)
                return BadRequest("File is empty.");

            if (!file.ContentType.StartsWith("image/"))
                return BadRequest("Only images are allowed.");

            if (string.IsNullOrWhiteSpace(contactName))
                return BadRequest("Contact name is required.");

            await using var fileStream = file.OpenReadStream();

            var fileId = await _googleDriveService.UploadContactIconAsync(
                fileStream,
                contactName,
                file.FileName,
                file.ContentType);

            return Ok(new { FileId = fileId });
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);

            return StatusCode(500, new
            {
                Error = exception.Message,
                ExceptionType = exception.GetType().FullName,
                StackTrace = exception.StackTrace
            });
        }
    }
    
    [HttpGet("{fileId}")]
    public async Task<IActionResult> GetImage(string fileId)
    {
        var fileBytes = await _googleDriveService.DownloadFileAsync(fileId);

        return File(fileBytes, "image/svg+xml");
    }
}