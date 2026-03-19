using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Controllers;

// ════════════════════════════════════════════════════════════════════
// VLANs
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class VlansController : ControllerBase
{
    private readonly AppDbContext _db;

    public VlansController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<Vlan>>> GetAll(
        [FromQuery] int? customerId,
        [FromQuery] int? nodeId,
        [FromQuery] int? zoneId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.Vlans
            .Include(v => v.Zone)
            .Include(v => v.Node)
            .Include(v => v.Customer)
            .Include(v => v.Type)
            .Include(v => v.Service)
            .AsQueryable();

        if (customerId.HasValue)
            query = query.Where(v => v.CustomerId == customerId);
        if (nodeId.HasValue)
            query = query.Where(v => v.NodeId == nodeId);
        if (zoneId.HasValue)
            query = query.Where(v => v.ZoneId == zoneId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(v =>
                v.Name.Contains(search) ||
                (v.Description != null && v.Description.Contains(search)));

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        return await query.OrderBy(v => v.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Vlan>> Get(int id)
    {
        var vlan = await _db.Vlans
            .Include(v => v.Zone).ThenInclude(z => z!.IpBands)
            .Include(v => v.Node)
            .Include(v => v.Customer)
            .Include(v => v.Type)
            .Include(v => v.Service)
            .FirstOrDefaultAsync(v => v.Id == id);

        return vlan == null ? NotFound() : Ok(vlan);
    }

    [HttpPost]
    public async Task<ActionResult<Vlan>> Create(Vlan vlan)
    {
        if (string.IsNullOrWhiteSpace(vlan.Name))
            return BadRequest(new { error = "VLAN name is required" });

        // Check unique name per customer
        var exists = await _db.Vlans.AnyAsync(v =>
            v.Name == vlan.Name && v.CustomerId == vlan.CustomerId);
        if (exists)
            return Conflict(new { error = $"VLAN '{vlan.Name}' already exists for this customer" });

        vlan.Timestamp = DateTime.UtcNow;
        _db.Vlans.Add(vlan);
        await _db.SaveChangesAsync();

        await _db.Entry(vlan).Reference(v => v.Zone).LoadAsync();
        await _db.Entry(vlan).Reference(v => v.Node).LoadAsync();
        await _db.Entry(vlan).Reference(v => v.Customer).LoadAsync();
        await _db.Entry(vlan).Reference(v => v.Type).LoadAsync();
        await _db.Entry(vlan).Reference(v => v.Service).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = vlan.Id }, vlan);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, Vlan vlan)
    {
        if (id != vlan.Id) return BadRequest();
        vlan.Timestamp = DateTime.UtcNow;
        _db.Entry(vlan).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var vlan = await _db.Vlans.FindAsync(id);
        if (vlan == null) return NotFound();

        vlan.Deleted = true;
        vlan.Timestamp = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// VLAN Types (reference data)
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/vlan-types")]
[Authorize]
public class VlanTypesController : ControllerBase
{
    private readonly AppDbContext _db;

    public VlanTypesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<VlanType>>> GetAll()
        => await _db.VlanTypes.OrderBy(t => t.Name).ToListAsync();

    [HttpPost]
    public async Task<ActionResult<VlanType>> Create(VlanType type)
    {
        _db.VlanTypes.Add(type);
        await _db.SaveChangesAsync();
        return Ok(type);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, VlanType type)
    {
        if (id != type.Id) return BadRequest();
        _db.Entry(type).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var type = await _db.VlanTypes.FindAsync(id);
        if (type == null) return NotFound();
        _db.VlanTypes.Remove(type);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// VLAN Services (reference data)
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/vlan-services")]
[Authorize]
public class VlanServicesController : ControllerBase
{
    private readonly AppDbContext _db;

    public VlanServicesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<VlanService>>> GetAll()
        => await _db.VlanServices.OrderBy(s => s.Name).ToListAsync();

    [HttpPost]
    public async Task<ActionResult<VlanService>> Create(VlanService service)
    {
        _db.VlanServices.Add(service);
        await _db.SaveChangesAsync();
        return Ok(service);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, VlanService service)
    {
        if (id != service.Id) return BadRequest();
        _db.Entry(service).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _db.VlanServices.FindAsync(id);
        if (service == null) return NotFound();
        _db.VlanServices.Remove(service);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
