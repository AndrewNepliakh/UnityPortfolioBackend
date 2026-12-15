using Microsoft.AspNetCore.Mvc;
using UnityPortfolio.Infrastructure.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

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

        using var image = await Image.LoadAsync(file.OpenReadStream());

        image.Mutate(context => context.Resize(new ResizeOptions
        {
            Size = new Size(200, 200),
            Mode = ResizeMode.Max
        }));

        await using var stream = new MemoryStream();

        await image.SaveAsWebpAsync(stream, new WebpEncoder
        {
            Quality = 80
        });

        stream.Position = 0;

        var fileId = await _googleDriveService.UploadFileAsync(
            stream,
            $"{Guid.NewGuid()}.webp",
            "image/webp");

        return Ok(new { FileId = fileId });
    }
}