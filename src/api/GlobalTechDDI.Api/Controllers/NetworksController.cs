using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NetworksController : ControllerBase
{
    private readonly AppDbContext _db;

    public NetworksController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<Network>>> GetAll(
        [FromQuery] int? routingDomainId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.Networks.Include(n => n.RoutingDomain).AsQueryable();

        if (routingDomainId.HasValue)
            query = query.Where(n => n.RoutingDomainId == routingDomainId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(n => n.IpAddress.Contains(search) || (n.Name != null && n.Name.Contains(search)));

        return await query.OrderBy(n => n.BeginNorm)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Network>> Get(int id)
    {
        var network = await _db.Networks
            .Include(n => n.RoutingDomain)
            .Include(n => n.IpBands)
            .FirstOrDefaultAsync(n => n.Id == id);
        return network == null ? NotFound() : Ok(network);
    }

    [HttpPost]
    public async Task<ActionResult<Network>> Create(Network network)
    {
        network.Timestamp = DateTime.UtcNow;
        _db.Networks.Add(network);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = network.Id }, network);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, Network network)
    {
        if (id != network.Id) return BadRequest();
        network.Timestamp = DateTime.UtcNow;
        _db.Entry(network).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var network = await _db.Networks.FindAsync(id);
        if (network == null) return NotFound();
        network.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
