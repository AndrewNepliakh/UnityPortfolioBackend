using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UnityPortfolio.Core.Entities;
using UnityPortfolio.Infrastructure.Data;

namespace UnityPortfolio.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExperienceController(PortfolioDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<Company>>> Get()
    {
        var companies = await context.Companies
            .OrderBy(company => company.SortOrder)
            .ToListAsync();

        return Ok(companies);
    }

    [HttpPost]
    public async Task<ActionResult<Company>> Create(Company company)
    {
        if (!ValidateCompany(company))
            return ValidationProblem(ModelState);
        
        company.Id = 0;

        context.Companies.Add(company);
        await context.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, company);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, Company company)
    {
        if (!ValidateCompany(company))
            return ValidationProblem(ModelState);
        
        var existing = await context.Companies.FindAsync(id);

        if (existing == null)
            return NotFound();

        existing.Name = company.Name;
        existing.Position = company.Position;
        existing.Description = company.Description;
        existing.LogoUrl = company.LogoUrl;
        existing.WebsiteUrl = company.WebsiteUrl;
        existing.StartDate = company.StartDate;
        existing.EndDate = company.EndDate;
        existing.SortOrder = company.SortOrder;

        await context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var company = await context.Companies.FindAsync(id);

        if (company == null)
            return NotFound();

        context.Companies.Remove(company);
        await context.SaveChangesAsync();

        return NoContent();
    }
    
    private bool ValidateCompany(Company company)
    {
        if (company.StartDate == default)
        {
            ModelState.AddModelError(nameof(company.StartDate), "Start date is required");
        }

        if (company.EndDate.HasValue &&
            company.EndDate.Value < company.StartDate)
        {
            ModelState.AddModelError(nameof(company.EndDate), "End date cannot be earlier than start date");
        }

        return ModelState.IsValid;
    }
}