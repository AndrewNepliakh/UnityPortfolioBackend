using Microsoft.AspNetCore.Mvc;
using UnityPortfolio.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.WebUtilities;
using UnityPortfolio.Infrastructure.Data;
using UnityPortfolio.Infrastructure.Services;

namespace UnityPortfolio.Api.Controllers;

[ApiController]
[Route("api/about")]
public class AboutController : ControllerBase
{
    private readonly PortfolioDbContext _dbContext;
    private readonly ILogger<AboutController> _logger;
    private readonly GoogleDriveService _googleDriveService;

    public AboutController(
        PortfolioDbContext dbContext,
        GoogleDriveService googleDriveService,
        ILogger<AboutController> logger)
    {
        _dbContext = dbContext;
        _googleDriveService = googleDriveService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<About>> Get()
    {
        var about = await _dbContext.About.FirstOrDefaultAsync();

        if (about == null) return NotFound();
        
        return Ok(about);
    }
    
    [HttpPost]
    public async Task<ActionResult<About>> Create([FromBody] About request)
    {
        var about = new About
        {
            FullName = request.FullName,
            Position = request.Position,
            Description = request.Description,
            AvatarUrl = request.AvatarUrl
        };

        _dbContext.About.Add(about);
        await _dbContext.SaveChangesAsync();
        
        await CleanupAvatarsAsync(about.AvatarUrl);

        return CreatedAtAction(nameof(Get), about);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] About request)
    {
        var about = await _dbContext.About.FirstOrDefaultAsync();
        
        if (about == null) return NotFound();

        about.FullName = request.FullName;
        about.Position = request.Position;
        about.Description = request.Description;
        about.AvatarUrl = request.AvatarUrl;

        await _dbContext.SaveChangesAsync();
        
        await CleanupAvatarsAsync(about.AvatarUrl);

        return NoContent();
    }
    
    private async Task CleanupAvatarsAsync(string? avatarUrl)
    {
        if (!Uri.TryCreate(avatarUrl, UriKind.Absolute, out var uri) ||
            uri.Host != "drive.google.com" ||
            uri.AbsolutePath != "/thumbnail")
            return;

        var query = QueryHelpers.ParseQuery(uri.Query);

        if (!query.TryGetValue("id", out var fileId))
            return;

        try
        {
            await _googleDriveService.DeleteOtherAvatarFilesAsync(fileId.ToString());
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to clean up old avatars.");
        }
    }
}