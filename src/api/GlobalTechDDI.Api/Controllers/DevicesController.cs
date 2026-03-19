using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;
using GlobalTechDDI.Api.Services;

namespace GlobalTechDDI.Api.Controllers;

// ════════════════════════════════════════════════════════════════════
// Devices
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DevicesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly DeviceService _svc;

    public DevicesController(AppDbContext db, DeviceService svc)
    {
        _db = db;
        _svc = svc;
    }

    [HttpGet]
    public async Task<ActionResult<List<Device>>> GetAll(
        [FromQuery] int? typeId,
        [FromQuery] int? nodeId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.Devices
            .Include(d => d.Type)
            .Include(d => d.Node)
            .AsQueryable();

        if (typeId.HasValue)
            query = query.Where(d => d.TypeId == typeId);
        if (nodeId.HasValue)
            query = query.Where(d => d.NodeId == nodeId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(d =>
                d.Label.Contains(search) ||
                (d.SerialNo != null && d.SerialNo.Contains(search)));

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        return await query.OrderBy(d => d.Label)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Device>> Get(int id)
    {
        var device = await _db.Devices
            .Include(d => d.Type)
            .Include(d => d.Node)
            .Include(d => d.Parent)
            .Include(d => d.Interfaces.Where(i => !i.Deleted))
                .ThenInclude(i => i.MacAddress)
            .Include(d => d.Interfaces.Where(i => !i.Deleted))
                .ThenInclude(i => i.IpAddress)
            .Include(d => d.Interfaces.Where(i => !i.Deleted))
                .ThenInclude(i => i.Hostname)
                    .ThenInclude(h => h!.DnsDomain)
            .Include(d => d.Interfaces.Where(i => !i.Deleted))
                .ThenInclude(i => i.Zone)
            .FirstOrDefaultAsync(d => d.Id == id);

        return device == null ? NotFound() : Ok(device);
    }

    [HttpPost]
    public async Task<ActionResult<Device>> Create(Device device)
    {
        if (string.IsNullOrWhiteSpace(device.Label))
            return BadRequest(new { error = "Device label is required" });

        device.Timestamp = DateTime.UtcNow;
        _db.Devices.Add(device);
        await _db.SaveChangesAsync();

        // Reload with includes
        await _db.Entry(device).Reference(d => d.Type).LoadAsync();
        await _db.Entry(device).Reference(d => d.Node).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = device.Id }, device);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, Device device)
    {
        if (id != device.Id) return BadRequest();
        device.Timestamp = DateTime.UtcNow;
        _db.Entry(device).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var device = await _db.Devices.FindAsync(id);
        if (device == null) return NotFound();

        // Check for child devices
        var hasChildren = await _db.Devices.AnyAsync(d => d.ParentId == id);
        if (hasChildren)
            return Conflict(new { error = "Cannot delete device with child devices" });

        device.Deleted = true;
        device.Timestamp = DateTime.UtcNow;

        // Soft-delete interfaces too
        var interfaces = await _db.DeviceInterfaces
            .IgnoreQueryFilters()
            .Where(i => i.DeviceId == id && !i.Deleted)
            .ToListAsync();
        foreach (var iface in interfaces)
        {
            iface.Deleted = true;
            iface.Timestamp = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Interfaces for device ──────────────────────────────────────

    [HttpGet("{id}/interfaces")]
    public async Task<ActionResult<List<DeviceInterface>>> GetInterfaces(int id)
    {
        var device = await _db.Devices.FindAsync(id);
        if (device == null) return NotFound();

        return await _db.DeviceInterfaces
            .Include(i => i.MacAddress)
            .Include(i => i.IpAddress)
            .Include(i => i.Hostname).ThenInclude(h => h!.DnsDomain)
            .Include(i => i.Zone)
            .Include(i => i.Customer)
            .Where(i => i.DeviceId == id)
            .OrderBy(i => i.Id)
            .ToListAsync();
    }

    [HttpPost("{id}/interfaces")]
    public async Task<ActionResult<DeviceInterface>> AddInterface(int id, AddInterfaceRequest req)
    {
        var (iface, error) = await _svc.AddInterface(
            id, req.MacAddress, req.IpAddressId, req.Hostname,
            req.DnsDomainId, req.ZoneId, req.CustomerId);

        if (error != null)
            return BadRequest(new { error });

        return Ok(iface);
    }
}

// ════════════════════════════════════════════════════════════════════
// Device Interfaces (standalone CRUD)
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/device-interfaces")]
[Authorize]
public class DeviceInterfacesController : ControllerBase
{
    private readonly AppDbContext _db;

    public DeviceInterfacesController(AppDbContext db) => _db = db;

    [HttpGet("{id}")]
    public async Task<ActionResult<DeviceInterface>> Get(int id)
    {
        var iface = await _db.DeviceInterfaces
            .Include(i => i.Device).ThenInclude(d => d.Type)
            .Include(i => i.MacAddress)
            .Include(i => i.IpAddress)
            .Include(i => i.Hostname).ThenInclude(h => h!.DnsDomain)
            .Include(i => i.Zone)
            .FirstOrDefaultAsync(i => i.Id == id);
        return iface == null ? NotFound() : Ok(iface);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DeviceInterface iface)
    {
        if (id != iface.Id) return BadRequest();
        iface.Timestamp = DateTime.UtcNow;
        _db.Entry(iface).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var iface = await _db.DeviceInterfaces.FindAsync(id);
        if (iface == null) return NotFound();

        // Unregister IP if assigned
        if (iface.IpAddressId.HasValue)
        {
            var ip = await _db.IpAddresses.FindAsync(iface.IpAddressId.Value);
            if (ip != null)
            {
                ip.Registered = false;
                ip.Timestamp = DateTime.UtcNow;
            }
        }

        iface.Deleted = true;
        iface.Timestamp = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// MAC Addresses
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/mac-addresses")]
[Authorize]
public class MacAddressesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly DeviceService _svc;

    public MacAddressesController(AppDbContext db, DeviceService svc)
    {
        _db = db;
        _svc = svc;
    }

    [HttpGet]
    public async Task<ActionResult<List<MacAddress>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.MacAddresses.AsQueryable();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(m => m.Address.Contains(search.ToUpperInvariant()));

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        return await query.OrderBy(m => m.Address)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<MacAddress>> Create(MacAddress mac)
    {
        var (isValid, normalized, error) = _svc.ValidateMac(mac.Address);
        if (!isValid)
            return BadRequest(new { error });

        if (await _svc.IsMacDuplicate(normalized!))
            return Conflict(new { error = $"MAC address {normalized} already exists" });

        mac.Address = normalized!;
        _db.MacAddresses.Add(mac);
        await _db.SaveChangesAsync();
        return Ok(mac);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var mac = await _db.MacAddresses.FindAsync(id);
        if (mac == null) return NotFound();

        // Check if in use
        var inUse = await _db.DeviceInterfaces.AnyAsync(i => i.MacAddressId == id);
        if (inUse)
            return Conflict(new { error = "MAC address is in use by a device interface" });

        mac.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// Hostnames
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HostnamesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly DeviceService _svc;

    public HostnamesController(AppDbContext db, DeviceService svc)
    {
        _db = db;
        _svc = svc;
    }

    [HttpGet]
    public async Task<ActionResult<List<Hostname>>> GetAll(
        [FromQuery] int? dnsDomainId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.Hostnames
            .Include(h => h.DnsDomain)
            .AsQueryable();

        if (dnsDomainId.HasValue)
            query = query.Where(h => h.DnsDomainId == dnsDomainId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(h => h.Name.Contains(search));

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        return await query.OrderBy(h => h.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Hostname>> Create(Hostname hostname)
    {
        var (isValid, error) = _svc.ValidateHostname(hostname.Name);
        if (!isValid)
            return BadRequest(new { error });

        if (await _svc.IsHostnameDuplicate(hostname.Name, hostname.DnsDomainId))
            return Conflict(new { error = $"Hostname '{hostname.Name}' already exists in this domain" });

        _db.Hostnames.Add(hostname);
        await _db.SaveChangesAsync();

        await _db.Entry(hostname).Reference(h => h.DnsDomain).LoadAsync();
        return Ok(hostname);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var hostname = await _db.Hostnames.FindAsync(id);
        if (hostname == null) return NotFound();

        var inUse = await _db.DeviceInterfaces.AnyAsync(i => i.HostnameId == id);
        if (inUse)
            return Conflict(new { error = "Hostname is in use by a device interface" });

        hostname.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// Device Types (read-only)
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/device-types")]
[Authorize]
public class DeviceTypesController : ControllerBase
{
    private readonly AppDbContext _db;

    public DeviceTypesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<DeviceType>>> GetAll()
        => await _db.DeviceTypes.OrderBy(t => t.Name).ToListAsync();
}

// ════════════════════════════════════════════════════════════════════
// Nodes (read-only list for dropdowns)
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NodesController : ControllerBase
{
    private readonly AppDbContext _db;
    public NodesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<Node>>> GetAll()
        => await _db.Nodes.Include(n => n.Customer)
            .Where(n => !n.Deleted)
            .OrderBy(n => n.Name).ToListAsync();
}

// ════════════════════════════════════════════════════════════════════
// Customers (read-only list for dropdowns)
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly AppDbContext _db;
    public CustomersController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<Customer>>> GetAll()
        => await _db.Customers.OrderBy(c => c.Name).ToListAsync();
}

// ════════════════════════════════════════════════════════════════════
// Zones (read-only list for dropdowns)
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ZonesController : ControllerBase
{
    private readonly AppDbContext _db;
    public ZonesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<Zone>>> GetAll()
        => await _db.Zones.Where(z => !z.Deleted).OrderBy(z => z.Name).ToListAsync();
}

// ════════════════════════════════════════════════════════════════════
// Global Search & Dashboard
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/search")]
[Authorize]
public class GlobalSearchController : ControllerBase
{
    private readonly DeviceService _svc;

    public GlobalSearchController(DeviceService svc) => _svc = svc;

    [HttpGet("global")]
    public async Task<ActionResult<GlobalSearchResult>> Search([FromQuery] string q)
    {
        return Ok(await _svc.GlobalSearch(q));
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly DeviceService _svc;

    public DashboardController(DeviceService svc) => _svc = svc;

    [HttpGet]
    public async Task<ActionResult<DashboardStats>> Get()
    {
        return Ok(await _svc.GetDashboardStats());
    }
}
