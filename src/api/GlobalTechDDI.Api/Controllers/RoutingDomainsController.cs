using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RoutingDomainsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RoutingDomainsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<RoutingDomain>>> GetAll([FromQuery] string? search)
    {
        var query = _db.RoutingDomains.Include(r => r.Customer).AsQueryable();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(r => r.Name.Contains(search) || (r.Description != null && r.Description.Contains(search)));
        return await query.OrderBy(r => r.Name).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<RoutingDomain>> Get(int id)
    {
        var rd = await _db.RoutingDomains
            .Include(r => r.Networks)
            .FirstOrDefaultAsync(r => r.Id == id);
        return rd == null ? NotFound() : Ok(rd);
    }

    [HttpPost]
    public async Task<ActionResult<RoutingDomain>> Create(RoutingDomain rd)
    {
        _db.RoutingDomains.Add(rd);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = rd.Id }, rd);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, RoutingDomain rd)
    {
        if (id != rd.Id) return BadRequest();
        _db.Entry(rd).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var rd = await _db.RoutingDomains.FindAsync(id);
        if (rd == null) return NotFound();
        _db.RoutingDomains.Remove(rd);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
