using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class IpBandsController : ControllerBase
{
    private readonly AppDbContext _db;

    public IpBandsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<IpBand>>> GetAll(
        [FromQuery] int? networkId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.IpBands.Include(b => b.Network).Include(b => b.Zone).AsQueryable();

        if (networkId.HasValue)
            query = query.Where(b => b.NetworkId == networkId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(b => b.IpAddress.Contains(search));

        return await query.OrderBy(b => b.IpAddress)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<IpBand>> Get(int id)
    {
        var band = await _db.IpBands
            .Include(b => b.Network)
            .Include(b => b.Zone)
            .Include(b => b.IpRanges)
            .FirstOrDefaultAsync(b => b.Id == id);
        return band == null ? NotFound() : Ok(band);
    }

    [HttpPost]
    public async Task<ActionResult<IpBand>> Create(IpBand band)
    {
        band.Timestamp = DateTime.UtcNow;
        _db.IpBands.Add(band);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = band.Id }, band);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, IpBand band)
    {
        if (id != band.Id) return BadRequest();
        band.Timestamp = DateTime.UtcNow;
        _db.Entry(band).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var band = await _db.IpBands.FindAsync(id);
        if (band == null) return NotFound();
        band.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
