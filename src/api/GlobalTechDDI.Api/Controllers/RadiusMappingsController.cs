using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Controllers;

[ApiController]
[Route("api/radius-mappings")]
[Authorize]
public class RadiusMappingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RadiusMappingsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<RadiusMapping>>> GetAll(
        [FromQuery] int? zoneId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.RadiusMappings
            .Include(r => r.Zone)
            .AsQueryable();

        if (zoneId.HasValue)
            query = query.Where(r => r.ZoneId == zoneId);

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        return await query.OrderBy(r => r.RadiusZone)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<RadiusMapping>> Get(int id)
    {
        var mapping = await _db.RadiusMappings
            .Include(r => r.Zone)
            .FirstOrDefaultAsync(r => r.Id == id);
        return mapping == null ? NotFound() : Ok(mapping);
    }

    [HttpPost]
    public async Task<ActionResult<RadiusMapping>> Create(RadiusMapping mapping)
    {
        mapping.Timestamp = DateTime.UtcNow;
        _db.RadiusMappings.Add(mapping);
        await _db.SaveChangesAsync();
        await _db.Entry(mapping).Reference(r => r.Zone).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = mapping.Id }, mapping);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, RadiusMapping mapping)
    {
        if (id != mapping.Id) return BadRequest();
        mapping.Timestamp = DateTime.UtcNow;
        _db.Entry(mapping).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var mapping = await _db.RadiusMappings.FindAsync(id);
        if (mapping == null) return NotFound();
        _db.RadiusMappings.Remove(mapping);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
