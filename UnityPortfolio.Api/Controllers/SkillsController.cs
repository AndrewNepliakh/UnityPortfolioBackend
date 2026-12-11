
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UnityPortfolio.Core.Entities;
using UnityPortfolio.Infrastructure.Data;

namespace UnityPortfolio.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SkillsController(PortfolioDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<Skill>>> GetSkills()
    {
        var skills = await context.Skills
            .OrderBy(skill => skill.SortOrder)
            .ToListAsync();

        return Ok(skills);
    }

    [HttpPost]
    public async Task<ActionResult<Skill>> CreateSkill(Skill skill)
    {
        if (!await ValidateSkill(skill))
            return ValidationProblem(ModelState);

        skill.Id = 0;

        context.Skills.Add(skill);
        await context.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, skill);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateSkill(int id, Skill skill)
    {
        if (!await ValidateSkill(skill))
            return ValidationProblem(ModelState);

        var existing = await context.Skills.FindAsync(id);

        if (existing == null)
            return NotFound();

        existing.Name = skill.Name;
        existing.CategoryId = skill.CategoryId;
        existing.SortOrder = skill.SortOrder;

        await context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSkill(int id)
    {
        var skill = await context.Skills.FindAsync(id);

        if (skill == null)
            return NotFound();

        context.Skills.Remove(skill);
        await context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("categories")]
    public async Task<ActionResult<List<SkillCategory>>> GetCategories()
    {
        var categories = await context.SkillCategories
            .OrderBy(category => category.SortOrder)
            .ToListAsync();

        return Ok(categories);
    }

    [HttpPost("categories")]
    public async Task<ActionResult<SkillCategory>> CreateCategory(SkillCategory category)
    {
        category.Id = 0;

        context.SkillCategories.Add(category);
        await context.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, category);
    }

    [HttpPut("categories/{id}")]
    public async Task<IActionResult> UpdateCategory(int id, SkillCategory category)
    {
        var existing = await context.SkillCategories.FindAsync(id);

        if (existing == null)
            return NotFound();

        existing.Name = category.Name;
        existing.SortOrder = category.SortOrder;

        await context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("categories/{id}")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await context.SkillCategories.FindAsync(id);

        if (category == null)
            return NotFound();

        context.SkillCategories.Remove(category);
        await context.SaveChangesAsync();

        return NoContent();
    }

    private async Task<bool> ValidateSkill(Skill skill)
    {
        var categoryExists = await context.SkillCategories
            .AnyAsync(category => category.Id == skill.CategoryId);

        if (!categoryExists)
        {
            ModelState.AddModelError(
                nameof(skill.CategoryId),
                "Skill category does not exist");
        }

        return ModelState.IsValid;
    }
}
