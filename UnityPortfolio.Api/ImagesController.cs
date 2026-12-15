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

        await using var stream = file.OpenReadStream();

        var fileId = await _googleDriveService.UploadFileAsync(
            stream,
            Path.GetFileName(file.FileName),
            file.ContentType);

        return Ok(new { FileId = fileId });
    }
}