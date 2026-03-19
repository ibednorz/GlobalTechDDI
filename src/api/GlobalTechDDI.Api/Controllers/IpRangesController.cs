using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;
using GlobalTechDDI.Api.Services;

namespace GlobalTechDDI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class IpRangesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IpamService _ipam;

    public IpRangesController(AppDbContext db, IpamService ipam)
    {
        _db = db;
        _ipam = ipam;
    }

    [HttpGet]
    public async Task<ActionResult<List<IpRange>>> GetAll(
        [FromQuery] int? ipBandId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.IpRanges.Include(r => r.IpBand).Include(r => r.Type).AsQueryable();

        if (ipBandId.HasValue)
            query = query.Where(r => r.IpBandId == ipBandId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(r => r.Begin.Contains(search) || r.End.Contains(search));

        return await query.OrderBy(r => r.BeginNorm)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<IpRange>> Get(int id)
    {
        var range = await _db.IpRanges
            .Include(r => r.IpBand)
            .Include(r => r.Type)
            .FirstOrDefaultAsync(r => r.Id == id);
        return range == null ? NotFound() : Ok(range);
    }

    [HttpPost]
    public async Task<ActionResult<IpRange>> Create(IpRange range)
    {
        // Auto-calculate normalized values
        if (!string.IsNullOrEmpty(range.Begin) && range.BeginNorm == 0)
            range.BeginNorm = IpHelper.Ipv4ToLong(range.Begin);
        if (!string.IsNullOrEmpty(range.End) && range.EndNorm == 0)
            range.EndNorm = IpHelper.Ipv4ToLong(range.End);

        if (range.BeginNorm > range.EndNorm)
            return BadRequest(new { error = "Begin IP must be before End IP" });

        // Auto-calculate IP count
        range.IpCount = (int)(range.EndNorm - range.BeginNorm + 1);
        if (range.IpCountFree == 0)
            range.IpCountFree = range.IpCount;

        // Check for overlapping ranges
        var overlap = await _ipam.FindOverlappingRange(range.IpBandId, range.BeginNorm, range.EndNorm);
        if (overlap != null)
            return Conflict(new { error = $"Range overlaps with existing range: {overlap.Begin} - {overlap.End}" });

        range.Timestamp = DateTime.UtcNow;
        _db.IpRanges.Add(range);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = range.Id }, range);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, IpRange range)
    {
        if (id != range.Id) return BadRequest();

        // Auto-calculate normalized values
        if (!string.IsNullOrEmpty(range.Begin) && range.BeginNorm == 0)
            range.BeginNorm = IpHelper.Ipv4ToLong(range.Begin);
        if (!string.IsNullOrEmpty(range.End) && range.EndNorm == 0)
            range.EndNorm = IpHelper.Ipv4ToLong(range.End);

        // Check for overlapping ranges (exclude self)
        var overlap = await _ipam.FindOverlappingRange(range.IpBandId, range.BeginNorm, range.EndNorm, id);
        if (overlap != null)
            return Conflict(new { error = $"Range overlaps with existing range: {overlap.Begin} - {overlap.End}" });

        range.Timestamp = DateTime.UtcNow;
        _db.Entry(range).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var range = await _db.IpRanges.FindAsync(id);
        if (range == null) return NotFound();
        range.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
