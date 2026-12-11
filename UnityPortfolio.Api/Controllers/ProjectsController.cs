using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UnityPortfolio.Core.Entities;
using UnityPortfolio.Infrastructure.Data;

namespace UnityPortfolio.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProjectsController(PortfolioDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<Project>>> Get()
    {
        var projects = await context.Projects
            .OrderBy(project => project.SortOrder)
            .ToListAsync();

        return Ok(projects);
    }

    [HttpPost]
    public async Task<ActionResult<Project>> Create(Project project)
    {
        if (!ValidateProject(project))
            return ValidationProblem(ModelState);
        
        project.Id = 0;

        context.Projects.Add(project);
        await context.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, project);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, Project project)
    {
        if (!ValidateProject(project))
            return ValidationProblem(ModelState);
        
        var existing = await context.Projects.FindAsync(id);

        if (existing == null)
            return NotFound();

        existing.Name = project.Name;
        existing.Description = project.Description;
        existing.ImageUrl = project.ImageUrl;
        existing.ProjectUrl = project.ProjectUrl;
        existing.Category = project.Category;
        existing.SortOrder = project.SortOrder;

        await context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var project = await context.Projects.FindAsync(id);

        if (project == null)
            return NotFound();

        context.Projects.Remove(project);
        await context.SaveChangesAsync();

        return NoContent();
    }
    
    private bool ValidateProject(Project project)
    {
        if (!Enum.IsDefined(project.Category))
        {
            ModelState.AddModelError(
                nameof(project.Category),
                "Invalid project category");
        }

        return ModelState.IsValid;
    }
}