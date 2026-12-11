using Microsoft.AspNetCore.Mvc;
using UnityPortfolio.Core.Enums;
using UnityPortfolio.Core.Entities;
using Microsoft.EntityFrameworkCore;
using UnityPortfolio.Infrastructure.Data;

namespace UnityPortfolio.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContactsController(PortfolioDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<Contact>>> Get()
    {
        var contacts = await context.Contacts
            .OrderBy(contact => contact.SortOrder)
            .ToListAsync();

        return Ok(contacts);
    }

    [HttpPost]
    public async Task<ActionResult<Contact>> Create(Contact contact)
    {
        if (contact.Action == ContactAction.OpenLink &&
            string.IsNullOrWhiteSpace(contact.Url))
        {
            return BadRequest("URL is required for OpenLink action");
        }
        
        contact.Id = 0;

        context.Contacts.Add(contact);
        await context.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, contact);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, Contact contact)
    {
        if (contact.Action == ContactAction.OpenLink &&
            string.IsNullOrWhiteSpace(contact.Url))
        {
            return BadRequest("URL is required for OpenLink action");
        }
        
        var existing = await context.Contacts.FindAsync(id);

        if (existing == null)
            return NotFound();

        existing.Name = contact.Name;
        existing.Value = contact.Value;
        existing.Url = contact.Url;
        existing.IconUrl = contact.IconUrl;
        existing.Action = contact.Action;
        existing.SortOrder = contact.SortOrder;

        await context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var contact = await context.Contacts.FindAsync(id);

        if (contact == null)
            return NotFound();

        context.Contacts.Remove(contact);
        await context.SaveChangesAsync();

        return NoContent();
    }
}