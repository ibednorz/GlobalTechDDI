using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;
using GlobalTechDDI.Api.Services;

namespace GlobalTechDDI.Api.Controllers;

// ════════════════════════════════════════════════════════════════════
// DNS Domains
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DnsDomainsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly DnsService _dns;

    public DnsDomainsController(AppDbContext db, DnsService dns)
    {
        _db = db;
        _dns = dns;
    }

    [HttpGet]
    public async Task<ActionResult<List<DnsDomain>>> GetAll(
        [FromQuery] int? customerId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.DnsDomains
            .Include(d => d.Customer)
            .Include(d => d.DdnsKey)
            .AsQueryable();
        if (customerId.HasValue)
            query = query.Where(d => d.CustomerId == customerId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(d => d.Domain.Contains(search) || (d.Details != null && d.Details.Contains(search)));

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        return await query.OrderBy(d => d.Domain)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DnsDomain>> Get(int id)
    {
        var domain = await _db.DnsDomains
            .Include(d => d.Records.Where(r => !r.Deleted)).ThenInclude(r => r.RecordType)
            .Include(d => d.Customer)
            .Include(d => d.DdnsKey)
            .Include(d => d.Node)
            .FirstOrDefaultAsync(d => d.Id == id);
        return domain == null ? NotFound() : Ok(domain);
    }

    [HttpPost]
    public async Task<ActionResult<DnsDomain>> Create(DnsDomain domain)
    {
        if (string.IsNullOrWhiteSpace(domain.Domain))
            return BadRequest(new { error = "Domain name is required" });

        if (!await _dns.IsDomainUnique(domain.Domain, domain.CustomerId))
            return Conflict(new { error = $"Domain '{domain.Domain}' already exists for this customer" });

        domain.Timestamp = DateTime.UtcNow;
        _db.DnsDomains.Add(domain);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = domain.Id }, domain);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DnsDomain domain)
    {
        if (id != domain.Id) return BadRequest();

        if (!await _dns.IsDomainUnique(domain.Domain, domain.CustomerId, id))
            return Conflict(new { error = $"Domain '{domain.Domain}' already exists for this customer" });

        domain.Timestamp = DateTime.UtcNow;
        _db.Entry(domain).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var domain = await _db.DnsDomains.FindAsync(id);
        if (domain == null) return NotFound();
        domain.Deleted = true;
        domain.Timestamp = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// DNS Records
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DnsRecordsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly DnsService _dns;

    public DnsRecordsController(AppDbContext db, DnsService dns)
    {
        _db = db;
        _dns = dns;
    }

    [HttpGet]
    public async Task<ActionResult<List<DnsRecord>>> GetByDomain([FromQuery] int domainId)
    {
        return await _db.DnsRecords
            .Include(r => r.RecordType)
            .Where(r => r.DnsDomainId == domainId)
            .OrderBy(r => r.RecordType.Name).ThenBy(r => r.Name)
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<DnsRecord>> Create(DnsRecord record)
    {
        var recordType = await _db.DnsRecordTypes.FindAsync(record.RecordTypeId);
        if (recordType == null)
            return BadRequest(new { error = "Invalid record type" });

        var (isValid, error) = _dns.ValidateRecord(record, recordType.Name);
        if (!isValid)
            return BadRequest(new { error });

        record.Timestamp = DateTime.UtcNow;
        _db.DnsRecords.Add(record);
        await _db.SaveChangesAsync();

        // Reload with RecordType
        await _db.Entry(record).Reference(r => r.RecordType).LoadAsync();
        return Ok(record);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DnsRecord record)
    {
        if (id != record.Id) return BadRequest();

        var recordType = await _db.DnsRecordTypes.FindAsync(record.RecordTypeId);
        if (recordType == null)
            return BadRequest(new { error = "Invalid record type" });

        var (isValid, error) = _dns.ValidateRecord(record, recordType.Name);
        if (!isValid)
            return BadRequest(new { error });

        record.Timestamp = DateTime.UtcNow;
        _db.Entry(record).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await _db.DnsRecords.FindAsync(id);
        if (record == null) return NotFound();
        record.Deleted = true;
        record.Timestamp = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// DNS Record Types (read-only)
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/dns-record-types")]
[Authorize]
public class DnsRecordTypesController : ControllerBase
{
    private readonly AppDbContext _db;

    public DnsRecordTypesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<DnsRecordType>>> GetAll()
        => await _db.DnsRecordTypes.OrderBy(t => t.Name).ToListAsync();
}

// ════════════════════════════════════════════════════════════════════
// DDNS Zones
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DdnsZonesController : ControllerBase
{
    private readonly AppDbContext _db;

    public DdnsZonesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<DdnsZone>>> GetAll(
        [FromQuery] int? customerId,
        [FromQuery] string? search)
    {
        var query = _db.DdnsZones
            .Include(z => z.Customer)
            .Include(z => z.ForwardDomain)
            .Include(z => z.Key)
            .AsQueryable();

        if (customerId.HasValue)
            query = query.Where(z => z.CustomerId == customerId);

        if (!string.IsNullOrEmpty(search))
            query = query.Where(z =>
                (z.ForwardDomain != null && z.ForwardDomain.Domain.Contains(search)) ||
                (z.ReverseOctetA != null && z.ReverseOctetA.Contains(search)) ||
                (z.ReverseOctetB != null && z.ReverseOctetB.Contains(search)) ||
                (z.ReverseOctetC != null && z.ReverseOctetC.Contains(search)));

        return await query.OrderBy(z => z.Id).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DdnsZone>> Get(int id)
    {
        var zone = await _db.DdnsZones
            .Include(z => z.Customer)
            .Include(z => z.ForwardDomain)
            .Include(z => z.Key)
            .FirstOrDefaultAsync(z => z.Id == id);
        return zone == null ? NotFound() : Ok(zone);
    }

    [HttpPost]
    public async Task<ActionResult<DdnsZone>> Create(DdnsZone zone)
    {
        _db.DdnsZones.Add(zone);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = zone.Id }, zone);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DdnsZone zone)
    {
        if (id != zone.Id) return BadRequest();
        _db.Entry(zone).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var zone = await _db.DdnsZones.FindAsync(id);
        if (zone == null) return NotFound();
        zone.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// DDNS Keys
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DdnsKeysController : ControllerBase
{
    private readonly AppDbContext _db;

    public DdnsKeysController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<DdnsKey>>> GetAll(
        [FromQuery] int? customerId,
        [FromQuery] string? search)
    {
        var query = _db.DdnsKeys.Include(k => k.Customer).AsQueryable();
        if (customerId.HasValue)
            query = query.Where(k => k.CustomerId == customerId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(k => k.Name.Contains(search));
        return await query.OrderBy(k => k.Name).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DdnsKey>> Get(int id)
    {
        var key = await _db.DdnsKeys
            .Include(k => k.Customer)
            .FirstOrDefaultAsync(k => k.Id == id);
        return key == null ? NotFound() : Ok(key);
    }

    [HttpPost]
    public async Task<ActionResult<DdnsKey>> Create(DdnsKey key)
    {
        if (string.IsNullOrWhiteSpace(key.Name))
            return BadRequest(new { error = "Key name is required" });

        // Check uniqueness
        if (await _db.DdnsKeys.AnyAsync(k => k.Name == key.Name))
            return Conflict(new { error = $"DDNS key '{key.Name}' already exists" });

        _db.DdnsKeys.Add(key);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = key.Id }, key);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DdnsKey key)
    {
        if (id != key.Id) return BadRequest();

        // Check uniqueness (exclude self)
        if (await _db.DdnsKeys.AnyAsync(k => k.Name == key.Name && k.Id != id))
            return Conflict(new { error = $"DDNS key '{key.Name}' already exists" });

        _db.Entry(key).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var key = await _db.DdnsKeys.FindAsync(id);
        if (key == null) return NotFound();

        // Check dependencies
        var usedByZones = await _db.DdnsZones.AnyAsync(z => z.KeyId == id && !z.Deleted);
        var usedByDomains = await _db.DnsDomains.AnyAsync(d => d.DdnsKeyId == id && !d.Deleted);
        if (usedByZones || usedByDomains)
            return Conflict(new { error = "Cannot delete key that is in use by DDNS zones or DNS domains" });

        key.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// DNS Operations (export, search, suggestions)
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/dns")]
[Authorize]
public class DnsOperationsController : ControllerBase
{
    private readonly DnsService _dns;

    public DnsOperationsController(DnsService dns) => _dns = dns;

    /// <summary>Export DNS zone as BIND zone file</summary>
    [HttpGet("export/{domainId}")]
    public async Task<IActionResult> ExportZone(int domainId)
    {
        var zoneFile = await _dns.ExportZoneFile(domainId);
        if (zoneFile == null) return NotFound();

        return File(
            System.Text.Encoding.UTF8.GetBytes(zoneFile),
            "text/plain",
            $"zone_{domainId}.db"
        );
    }

    /// <summary>Global DNS search across domains and records</summary>
    [HttpGet("search")]
    public async Task<ActionResult<DnsSearchResult>> Search([FromQuery] string q)
    {
        return Ok(await _dns.GlobalSearch(q));
    }

    /// <summary>Get IPAM-based suggestions for DNS records</summary>
    [HttpGet("suggestions/{domainId}")]
    public async Task<ActionResult<List<DnsSuggestion>>> GetSuggestions(int domainId)
    {
        return Ok(await _dns.GetSuggestionsFromIpam(domainId));
    }
}
