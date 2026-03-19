using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class IpAddressesController : ControllerBase
{
    private readonly AppDbContext _db;

    public IpAddressesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<IpAddress>>> GetAll(
        [FromQuery] int? ipRangeId,
        [FromQuery] string? search,
        [FromQuery] bool? registeredOnly,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.IpAddresses.Include(a => a.IpRange).AsQueryable();

        if (ipRangeId.HasValue)
            query = query.Where(a => a.IpRangeId == ipRangeId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(a => a.Address.Contains(search));
        if (registeredOnly == true)
            query = query.Where(a => a.Registered);

        return await query.OrderBy(a => a.AddressNorm)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<IpAddress>> Get(int id)
    {
        var addr = await _db.IpAddresses
            .Include(a => a.IpRange)
            .FirstOrDefaultAsync(a => a.Id == id);
        return addr == null ? NotFound() : Ok(addr);
    }

    [HttpPost]
    public async Task<ActionResult<IpAddress>> Create(IpAddress addr)
    {
        addr.Timestamp = DateTime.UtcNow;
        _db.IpAddresses.Add(addr);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = addr.Id }, addr);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, IpAddress addr)
    {
        if (id != addr.Id) return BadRequest();
        addr.Timestamp = DateTime.UtcNow;
        _db.Entry(addr).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var addr = await _db.IpAddresses.FindAsync(id);
        if (addr == null) return NotFound();
        addr.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
