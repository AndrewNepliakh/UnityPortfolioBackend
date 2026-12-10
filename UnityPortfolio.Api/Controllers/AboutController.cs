using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UnityPortfolio.Core.Entities;
using UnityPortfolio.Infrastructure.Data;

namespace UnityPortfolio.Api.Controllers;

[ApiController]
[Route("api/about")]
public class AboutController : ControllerBase
{
    private readonly PortfolioDbContext _dbContext;
    
    public AboutController(PortfolioDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<About>> Get()
    {
        var about = await _dbContext.About.FirstOrDefaultAsync();

        if (about == null) return NotFound();
        
        return Ok(about);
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

        return NoContent();
    }
}