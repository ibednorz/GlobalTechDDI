using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Controllers;

[ApiController]
[Route("api/connectivity-templates")]
[Authorize]
public class ConnectivityTemplatesController : ControllerBase
{
    private readonly AppDbContext _db;

    public ConnectivityTemplatesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<ConnectivityTemplate>>> GetAll(
        [FromQuery] int? customerId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.ConnectivityTemplates
            .Include(t => t.Customer)
            .AsQueryable();

        if (customerId.HasValue)
            query = query.Where(t => t.CustomerId == customerId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(t =>
                t.Name.Contains(search) ||
                (t.Description != null && t.Description.Contains(search)));

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        return await query.OrderBy(t => t.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ConnectivityTemplate>> Get(int id)
    {
        var tmpl = await _db.ConnectivityTemplates
            .Include(t => t.Customer)
            .FirstOrDefaultAsync(t => t.Id == id);
        return tmpl == null ? NotFound() : Ok(tmpl);
    }

    [HttpPost]
    public async Task<ActionResult<ConnectivityTemplate>> Create(ConnectivityTemplate tmpl)
    {
        if (string.IsNullOrWhiteSpace(tmpl.Name))
            return BadRequest(new { error = "Template name is required" });

        tmpl.Timestamp = DateTime.UtcNow;
        _db.ConnectivityTemplates.Add(tmpl);
        await _db.SaveChangesAsync();
        await _db.Entry(tmpl).Reference(t => t.Customer).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = tmpl.Id }, tmpl);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, ConnectivityTemplate tmpl)
    {
        if (id != tmpl.Id) return BadRequest();
        tmpl.Timestamp = DateTime.UtcNow;
        _db.Entry(tmpl).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var tmpl = await _db.ConnectivityTemplates.FindAsync(id);
        if (tmpl == null) return NotFound();
        tmpl.Deleted = true;
        tmpl.Timestamp = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
