using System.Globalization;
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
public class ImportController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IpamService _ipam;

    public ImportController(AppDbContext db, IpamService ipam)
    {
        _db = db;
        _ipam = ipam;
    }

    /// <summary>GET /api/import — list all import jobs</summary>
    [HttpGet]
    public async Task<ActionResult<List<ImportJob>>> GetAll(
        [FromQuery] string? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.ImportJobs.AsQueryable();
        if (!string.IsNullOrEmpty(type))
            query = query.Where(j => j.ImportType == type);

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        return await query.OrderByDescending(j => j.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    /// <summary>POST /api/import/devices — import devices from CSV</summary>
    [HttpPost("devices")]
    public async Task<ActionResult<ImportJob>> ImportDevices(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "File is required" });

        var job = new ImportJob
        {
            ImportType = "Device",
            Filename = file.FileName,
            Initiator = User.Identity?.Name,
            Status = "Processing"
        };
        _db.ImportJobs.Add(job);
        await _db.SaveChangesAsync();

        try
        {
            using var reader = new StreamReader(file.OpenReadStream());
            var headerLine = await reader.ReadLineAsync();
            if (headerLine == null)
            {
                job.Status = "Failed";
                job.ErrorDetails = "Empty file";
                await _db.SaveChangesAsync();
                return BadRequest(new { error = "Empty file" });
            }

            var headers = headerLine.Split(';').Select(h => h.Trim().ToLowerInvariant()).ToArray();
            var labelIdx = Array.IndexOf(headers, "label");
            var typeIdx = Array.IndexOf(headers, "type");
            var serialIdx = Array.IndexOf(headers, "serialno");
            var nodeIdx = Array.IndexOf(headers, "node");
            var macIdx = Array.IndexOf(headers, "mac");
            var ipIdx = Array.IndexOf(headers, "ip");
            var hostnameIdx = Array.IndexOf(headers, "hostname");

            if (labelIdx < 0)
            {
                job.Status = "Failed";
                job.ErrorDetails = "Missing required column: label";
                await _db.SaveChangesAsync();
                return BadRequest(new { error = "Missing required column: label" });
            }

            var errors = new List<string>();
            var lineNum = 1;

            while (!reader.EndOfStream)
            {
                lineNum++;
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cols = line.Split(';');
                try
                {
                    var label = cols.ElementAtOrDefault(labelIdx)?.Trim() ?? "";
                    if (string.IsNullOrEmpty(label))
                    {
                        errors.Add($"Line {lineNum}: empty label");
                        continue;
                    }

                    // Resolve type
                    int? deviceTypeId = null;
                    if (typeIdx >= 0)
                    {
                        var typeName = cols.ElementAtOrDefault(typeIdx)?.Trim();
                        if (!string.IsNullOrEmpty(typeName))
                        {
                            var dt = await _db.DeviceTypes.FirstOrDefaultAsync(t => t.Name == typeName);
                            deviceTypeId = dt?.Id;
                        }
                    }

                    // Resolve node
                    int? nodeId = null;
                    if (nodeIdx >= 0)
                    {
                        var nodeName = cols.ElementAtOrDefault(nodeIdx)?.Trim();
                        if (!string.IsNullOrEmpty(nodeName))
                        {
                            var n = await _db.Nodes.FirstOrDefaultAsync(x => x.Name == nodeName);
                            nodeId = n?.Id;
                        }
                    }

                    var device = new Device
                    {
                        Label = label,
                        TypeId = deviceTypeId,
                        NodeId = nodeId,
                        SerialNo = serialIdx >= 0 ? cols.ElementAtOrDefault(serialIdx)?.Trim() : null,
                        Timestamp = DateTime.UtcNow,
                        Editor = "import"
                    };
                    _db.Devices.Add(device);
                    await _db.SaveChangesAsync();
                    job.SuccessCount++;
                }
                catch (Exception ex)
                {
                    errors.Add($"Line {lineNum}: {ex.Message}");
                    job.ErrorCount++;
                }
            }

            job.Status = errors.Count == 0 ? "Completed" : "Completed";
            job.ErrorDetails = errors.Count > 0 ? string.Join("\n", errors.Take(100)) : null;
            job.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return Ok(job);
        }
        catch (Exception ex)
        {
            job.Status = "Failed";
            job.ErrorDetails = ex.Message;
            job.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>POST /api/import/networks — import networks from CSV</summary>
    [HttpPost("networks")]
    public async Task<ActionResult<ImportJob>> ImportNetworks(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "File is required" });

        var job = new ImportJob
        {
            ImportType = "Network",
            Filename = file.FileName,
            Initiator = User.Identity?.Name,
            Status = "Processing"
        };
        _db.ImportJobs.Add(job);
        await _db.SaveChangesAsync();

        try
        {
            using var reader = new StreamReader(file.OpenReadStream());
            var headerLine = await reader.ReadLineAsync();
            if (headerLine == null)
            {
                job.Status = "Failed";
                job.ErrorDetails = "Empty file";
                await _db.SaveChangesAsync();
                return BadRequest(new { error = "Empty file" });
            }

            var headers = headerLine.Split(';').Select(h => h.Trim().ToLowerInvariant()).ToArray();
            var nameIdx = Array.IndexOf(headers, "name");
            var cidrIdx = Array.IndexOf(headers, "cidr");
            var rdIdx = Array.IndexOf(headers, "routingdomain");
            var descIdx = Array.IndexOf(headers, "description");

            if (cidrIdx < 0)
            {
                job.Status = "Failed";
                job.ErrorDetails = "Missing required column: cidr";
                await _db.SaveChangesAsync();
                return BadRequest(new { error = "Missing required column: cidr" });
            }

            var errors = new List<string>();
            var lineNum = 1;

            while (!reader.EndOfStream)
            {
                lineNum++;
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cols = line.Split(';');
                try
                {
                    var cidr = cols.ElementAtOrDefault(cidrIdx)?.Trim() ?? "";
                    if (string.IsNullOrEmpty(cidr))
                    {
                        errors.Add($"Line {lineNum}: empty CIDR");
                        continue;
                    }

                    // Parse CIDR to get begin/end normalized
                    var (ipAddr, prefixLen) = IpHelper.ParseCidr(cidr);
                    var beginLong = IpHelper.Ipv4ToLong(IpHelper.NetworkAddress(ipAddr, prefixLen));
                    var endLong = IpHelper.Ipv4ToLong(IpHelper.BroadcastAddress(ipAddr, prefixLen));

                    // Resolve routing domain
                    int? routingDomainId = null;
                    if (rdIdx >= 0)
                    {
                        var rdName = cols.ElementAtOrDefault(rdIdx)?.Trim();
                        if (!string.IsNullOrEmpty(rdName))
                        {
                            var rd = await _db.RoutingDomains.FirstOrDefaultAsync(x => x.Name == rdName);
                            routingDomainId = rd?.Id;
                        }
                    }

                    var network = new Network
                    {
                        IpAddress = ipAddr,
                        Cidr = prefixLen,
                        Name = nameIdx >= 0 ? cols.ElementAtOrDefault(nameIdx)?.Trim() ?? cidr : cidr,
                        BeginNorm = beginLong,
                        EndNorm = endLong,
                        RoutingDomainId = routingDomainId,
                        Description = descIdx >= 0 ? cols.ElementAtOrDefault(descIdx)?.Trim() : null,
                        Timestamp = DateTime.UtcNow,
                        Editor = "import"
                    };
                    _db.Networks.Add(network);
                    await _db.SaveChangesAsync();
                    job.SuccessCount++;
                }
                catch (Exception ex)
                {
                    errors.Add($"Line {lineNum}: {ex.Message}");
                    job.ErrorCount++;
                }
            }

            job.Status = "Completed";
            job.ErrorDetails = errors.Count > 0 ? string.Join("\n", errors.Take(100)) : null;
            job.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return Ok(job);
        }
        catch (Exception ex)
        {
            job.Status = "Failed";
            job.ErrorDetails = ex.Message;
            job.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return StatusCode(500, new { error = ex.Message });
        }
    }
}
