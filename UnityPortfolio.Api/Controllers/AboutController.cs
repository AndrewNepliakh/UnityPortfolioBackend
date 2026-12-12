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

        return NoContent();
    }
}