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
public class DhcpServersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly DhcpService _dhcp;

    public DhcpServersController(AppDbContext db, DhcpService dhcp)
    {
        _db = db;
        _dhcp = dhcp;
    }

    [HttpGet]
    public async Task<ActionResult<List<DhcpServer>>> GetAll([FromQuery] string? search)
    {
        var query = _db.DhcpServers
            .Include(s => s.Node)
            .Include(s => s.Customer)
            .AsQueryable();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(s => s.Name.Contains(search) || (s.IpAddress != null && s.IpAddress.Contains(search)));
        return await query.OrderBy(s => s.Name).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DhcpServer>> Get(int id)
    {
        var server = await _db.DhcpServers
            .Include(s => s.Node)
            .Include(s => s.Customer)
            .FirstOrDefaultAsync(s => s.Id == id);
        return server == null ? NotFound() : Ok(server);
    }

    [HttpPost]
    public async Task<ActionResult<DhcpServer>> Create(DhcpServer server)
    {
        _db.DhcpServers.Add(server);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = server.Id }, server);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DhcpServer server)
    {
        if (id != server.Id) return BadRequest();
        _db.Entry(server).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var server = await _db.DhcpServers.FindAsync(id);
        if (server == null) return NotFound();
        server.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DhcpFailoversController : ControllerBase
{
    private readonly AppDbContext _db;

    public DhcpFailoversController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<DhcpFailover>>> GetAll([FromQuery] string? search)
    {
        var query = _db.DhcpFailovers
            .Include(f => f.PrimaryServer)
            .Include(f => f.SecondaryServer)
            .AsQueryable();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(f => f.Name.Contains(search));
        return await query.OrderBy(f => f.Name).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DhcpFailover>> Get(int id)
    {
        var fo = await _db.DhcpFailovers
            .Include(f => f.PrimaryServer)
            .Include(f => f.SecondaryServer)
            .Include(f => f.ParameterSets).ThenInclude(p => p.ParameterSet)
            .FirstOrDefaultAsync(f => f.Id == id);
        return fo == null ? NotFound() : Ok(fo);
    }

    [HttpPost]
    public async Task<ActionResult<DhcpFailover>> Create(DhcpFailover failover)
    {
        if (failover.PrimaryServerId == failover.SecondaryServerId)
            return BadRequest("Primary and secondary server must be different");

        _db.DhcpFailovers.Add(failover);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = failover.Id }, failover);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DhcpFailover failover)
    {
        if (id != failover.Id) return BadRequest();
        if (failover.PrimaryServerId == failover.SecondaryServerId)
            return BadRequest("Primary and secondary server must be different");
        _db.Entry(failover).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var fo = await _db.DhcpFailovers.FindAsync(id);
        if (fo == null) return NotFound();
        fo.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SharedNetworksController : ControllerBase
{
    private readonly AppDbContext _db;

    public SharedNetworksController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<SharedNetwork>>> GetAll([FromQuery] string? search)
    {
        var query = _db.SharedNetworks
            .Include(s => s.Failover)
            .Include(s => s.Customer)
            .AsQueryable();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(s => s.Name.Contains(search));
        return await query.OrderBy(s => s.Name).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SharedNetwork>> Get(int id)
    {
        var sn = await _db.SharedNetworks
            .Include(s => s.Failover)
            .Include(s => s.Customer)
            .Include(s => s.IpBands.Where(b => !b.Deleted))
            .FirstOrDefaultAsync(s => s.Id == id);
        return sn == null ? NotFound() : Ok(sn);
    }

    [HttpPost]
    public async Task<ActionResult<SharedNetwork>> Create(SharedNetwork sn)
    {
        _db.SharedNetworks.Add(sn);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = sn.Id }, sn);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, SharedNetwork sn)
    {
        if (id != sn.Id) return BadRequest();
        _db.Entry(sn).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var sn = await _db.SharedNetworks.FindAsync(id);
        if (sn == null) return NotFound();
        sn.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/dhcp-parameters")]
[Authorize]
public class DhcpParametersController : ControllerBase
{
    private readonly AppDbContext _db;

    public DhcpParametersController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<DhcpParameter>>> GetAll([FromQuery] int? customerId)
    {
        var query = _db.DhcpParameters.AsQueryable();
        if (customerId.HasValue)
            query = query.Where(p => p.CustomerId == null || p.CustomerId == customerId);
        return await query.OrderBy(p => p.Name).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DhcpParameter>> Get(int id)
    {
        var param = await _db.DhcpParameters.FindAsync(id);
        return param == null ? NotFound() : Ok(param);
    }

    [HttpPost]
    public async Task<ActionResult<DhcpParameter>> Create(DhcpParameter param)
    {
        _db.DhcpParameters.Add(param);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = param.Id }, param);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DhcpParameter param)
    {
        if (id != param.Id) return BadRequest();
        _db.Entry(param).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var param = await _db.DhcpParameters.FindAsync(id);
        if (param == null) return NotFound();
        _db.DhcpParameters.Remove(param);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/dhcp-options")]
[Authorize]
public class DhcpOptionsController : ControllerBase
{
    private readonly AppDbContext _db;

    public DhcpOptionsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<DhcpOption>>> GetAll([FromQuery] int? customerId)
    {
        var query = _db.DhcpOptions
            .Include(o => o.SubOptions)
            .AsQueryable();
        if (customerId.HasValue)
            query = query.Where(o => o.CustomerId == null || o.CustomerId == customerId);
        return await query.OrderBy(o => o.Code).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DhcpOption>> Get(int id)
    {
        var opt = await _db.DhcpOptions
            .Include(o => o.SubOptions)
            .FirstOrDefaultAsync(o => o.Id == id);
        return opt == null ? NotFound() : Ok(opt);
    }

    [HttpPost]
    public async Task<ActionResult<DhcpOption>> Create(DhcpOption option)
    {
        _db.DhcpOptions.Add(option);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = option.Id }, option);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DhcpOption option)
    {
        if (id != option.Id) return BadRequest();
        _db.Entry(option).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var opt = await _db.DhcpOptions.Include(o => o.SubOptions).FirstOrDefaultAsync(o => o.Id == id);
        if (opt == null) return NotFound();
        _db.DhcpSubOptions.RemoveRange(opt.SubOptions);
        _db.DhcpOptions.Remove(opt);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/dhcp-parameter-sets")]
[Authorize]
public class DhcpParameterSetsController : ControllerBase
{
    private readonly AppDbContext _db;

    public DhcpParameterSetsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<DhcpParameterSet>>> GetAll([FromQuery] bool? isOptionSet, [FromQuery] int? customerId)
    {
        var query = _db.DhcpParameterSets
            .Include(ps => ps.Params).ThenInclude(p => p.Parameter)
            .Include(ps => ps.Options).ThenInclude(o => o.Option)
            .Include(ps => ps.SetType)
            .AsQueryable();
        if (isOptionSet.HasValue)
            query = query.Where(ps => ps.IsOptionSet == isOptionSet);
        if (customerId.HasValue)
            query = query.Where(ps => ps.CustomerId == null || ps.CustomerId == customerId);
        return await query.OrderBy(ps => ps.Name).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DhcpParameterSet>> Get(int id)
    {
        var ps = await _db.DhcpParameterSets
            .Include(p => p.Params).ThenInclude(pp => pp.Parameter)
            .Include(p => p.Options).ThenInclude(po => po.Option)
            .Include(p => p.SetType)
            .FirstOrDefaultAsync(p => p.Id == id);
        return ps == null ? NotFound() : Ok(ps);
    }

    [HttpPost]
    public async Task<ActionResult<DhcpParameterSet>> Create(DhcpParameterSet ps)
    {
        _db.DhcpParameterSets.Add(ps);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = ps.Id }, ps);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DhcpParameterSet ps)
    {
        if (id != ps.Id) return BadRequest();

        var existing = await _db.DhcpParameterSets
            .Include(p => p.Params)
            .Include(p => p.Options)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (existing == null) return NotFound();

        existing.Name = ps.Name;
        existing.Description = ps.Description;
        existing.IsOptionSet = ps.IsOptionSet;
        existing.CustomerId = ps.CustomerId;
        existing.TypeId = ps.TypeId;

        // Replace params
        _db.DhcpParameterSetParams.RemoveRange(existing.Params);
        foreach (var param in ps.Params)
        {
            param.ParameterSetId = id;
            param.Id = 0;
            _db.DhcpParameterSetParams.Add(param);
        }

        // Replace options
        _db.DhcpParameterSetOptions.RemoveRange(existing.Options);
        foreach (var opt in ps.Options)
        {
            opt.ParameterSetId = id;
            opt.Id = 0;
            _db.DhcpParameterSetOptions.Add(opt);
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var ps = await _db.DhcpParameterSets.FindAsync(id);
        if (ps == null) return NotFound();
        ps.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/dhcp-exports")]
[Authorize]
public class DhcpExportsController : ControllerBase
{
    private readonly AppDbContext _db;

    public DhcpExportsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<DhcpExport>>> GetAll()
    {
        return await _db.DhcpExports
            .Include(e => e.DdnsKey)
            .Include(e => e.ParameterSets).ThenInclude(p => p.ParameterSet)
            .OrderBy(e => e.Name)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DhcpExport>> Get(int id)
    {
        var export = await _db.DhcpExports
            .Include(e => e.DdnsKey)
            .Include(e => e.ParameterSets).ThenInclude(p => p.ParameterSet)
            .FirstOrDefaultAsync(e => e.Id == id);
        return export == null ? NotFound() : Ok(export);
    }

    [HttpPost]
    public async Task<ActionResult<DhcpExport>> Create(DhcpExport export)
    {
        _db.DhcpExports.Add(export);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = export.Id }, export);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DhcpExport export)
    {
        if (id != export.Id) return BadRequest();
        _db.Entry(export).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var export = await _db.DhcpExports.FindAsync(id);
        if (export == null) return NotFound();
        export.Deleted = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/dhcp")]
[Authorize]
public class DhcpController : ControllerBase
{
    private readonly DhcpService _dhcp;
    private readonly ExportFileService _export;

    public DhcpController(DhcpService dhcp, ExportFileService export)
    {
        _dhcp = dhcp;
        _export = export;
    }

    [HttpGet("tree")]
    public async Task<ActionResult> GetTree()
    {
        return Ok(await _dhcp.GetTreeAsync());
    }

    [HttpGet("scopes/{serverId}")]
    public async Task<ActionResult> GetScopes(int serverId)
    {
        return Ok(await _dhcp.GetScopesAsync(serverId));
    }

    [HttpGet("export/{serverId}")]
    public async Task<ActionResult> Export(int serverId)
    {
        var config = await _dhcp.GenerateConfigAsync(serverId);
        return Content(config, "text/plain");
    }

    [HttpGet("export/{serverId}/nwl")]
    public async Task<ActionResult> ExportNwl(int serverId)
    {
        var nwl = await _dhcp.GenerateNwlAsync(serverId);
        if (string.IsNullOrEmpty(nwl)) return NotFound();
        return Content(nwl, "text/plain");
    }

    /// <summary>
    /// Export DHCP config as gzip-compressed file (dhcpd.conf.gz)
    /// </summary>
    [HttpGet("export/{serverId}/gz")]
    public async Task<ActionResult> ExportGzip(int serverId)
    {
        var config = await _dhcp.GenerateConfigAsync(serverId);
        var compressed = _export.CompressGzip(config);
        return File(compressed, "application/gzip", $"dhcpd.{serverId}.conf.gz");
    }

    /// <summary>
    /// Get MD5 hash of DHCP config
    /// </summary>
    [HttpGet("export/{serverId}/md5")]
    public async Task<ActionResult> ExportMd5(int serverId)
    {
        var config = await _dhcp.GenerateConfigAsync(serverId);
        var md5 = _export.ComputeMd5(config);
        return Content(md5, "text/plain");
    }

    /// <summary>
    /// Get .flag metadata file for DHCP export
    /// </summary>
    [HttpGet("export/{serverId}/flag")]
    public async Task<ActionResult> ExportFlag(int serverId)
    {
        var server = await _dhcp.GetServerNameAsync(serverId);
        if (server == null) return NotFound();

        var config = await _dhcp.GenerateConfigAsync(serverId);
        var flag = _export.GenerateFlag($"dhcpd.{server}.conf.gz", config);
        return Content(flag, "text/plain");
    }

    /// <summary>
    /// Write full DHCP export to disk (conf.gz + .md5 + .flag)
    /// </summary>
    [HttpPost("export/{serverId}/write")]
    public async Task<ActionResult> WriteExportToDisk(int serverId, [FromQuery] string? outputPath)
    {
        var server = await _dhcp.GetServerNameAsync(serverId);
        if (server == null) return NotFound();

        var config = await _dhcp.GenerateConfigAsync(serverId);
        var filename = $"dhcpd.{server}.conf";

        var path = outputPath ?? Path.Combine(Path.GetTempPath(), "dhcp-exports");
        await _export.WriteExportToDiskAsync(path, filename, config, gzip: true);

        // Also write NWL
        var nwl = await _dhcp.GenerateNwlAsync(serverId);
        if (!string.IsNullOrEmpty(nwl))
        {
            var nwlFilename = $"{server}.nwl";
            await _export.WriteExportToDiskAsync(path, nwlFilename, nwl, gzip: false);
        }

        return Ok(new { path, files = new[] { filename + ".gz", filename + ".gz.md5", server + ".flag", server + ".nwl" } });
    }
}
