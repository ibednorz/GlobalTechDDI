using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GlobalTechDDI.Api.Services;

namespace GlobalTechDDI.Api.Controllers;

/// <summary>
/// Export controller — DNS CSV and RADIUS exports matching the original GlobalTech format.
/// DNS endpoints mirror: DNS_&lt;Customer&gt;.csv, DNS_ALL_Customer.csv, DNS_NAT_NEW.csv, DNSIPV6_&lt;Customer&gt;.csv
/// RADIUS endpoints mirror: RadiusExport_FQDN.txt, RadiusExport_MAC.txt
/// </summary>
[ApiController]
[Route("api/export")]
[Authorize]
public class ExportController : ControllerBase
{
    private readonly DnsExportService _dnsExport;
    private readonly RadiusExportService _radiusExport;
    private readonly ExportFileService _fileService;
    private readonly ILogger<ExportController> _logger;

    public ExportController(DnsExportService dnsExport, RadiusExportService radiusExport,
        ExportFileService fileService, ILogger<ExportController> logger)
    {
        _dnsExport = dnsExport;
        _radiusExport = radiusExport;
        _fileService = fileService;
        _logger = logger;
    }

    // ── B1: DNS CSV per-customer ────────────────────────────────────

    /// <summary>Export DNS records as CSV for a specific customer (DNS_&lt;Customer&gt;.csv)</summary>
    [HttpGet("dns/csv/{customerId}")]
    public async Task<IActionResult> ExportDnsCsvCustomer(int customerId, [FromQuery] bool md5 = false)
    {
        try
        {
            var csv = await _dnsExport.ExportCsvForCustomer(customerId);
            if (csv == null) return NotFound(new { error = "Customer not found" });

            if (md5) return Ok(new { md5 = _fileService.ComputeMd5(csv) });

            return File(Encoding.UTF8.GetBytes(csv), "text/csv", $"DNS_{customerId}.csv");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DNS CSV export failed for customer {Id}", customerId);
            return StatusCode(500, new { error = $"DNS CSV export failed: {ex.Message}" });
        }
    }

    // ── B2: DNS CSV all-customers ───────────────────────────────────

    /// <summary>Export DNS records as CSV for all customers with DnsExport=true (DNS_ALL_Customer.csv)</summary>
    [HttpGet("dns/csv/all")]
    public async Task<IActionResult> ExportDnsCsvAll([FromQuery] bool md5 = false)
    {
        try
        {
            var csv = await _dnsExport.ExportCsvAll();

            if (md5) return Ok(new { md5 = _fileService.ComputeMd5(csv) });

            return File(Encoding.UTF8.GetBytes(csv), "text/csv", "DNS_ALL_Customer.csv");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DNS CSV all-customers export failed");
            return StatusCode(500, new { error = $"DNS CSV export failed: {ex.Message}" });
        }
    }

    // ── B3: DNS NAT format ──────────────────────────────────────────

    /// <summary>Export DNS records in NAT format (DNS_NAT_NEW.csv)</summary>
    [HttpGet("dns/nat")]
    public async Task<IActionResult> ExportDnsNat([FromQuery] bool md5 = false)
    {
        try
        {
            var csv = await _dnsExport.ExportNat();

            if (md5) return Ok(new { md5 = _fileService.ComputeMd5(csv) });

            return File(Encoding.UTF8.GetBytes(csv), "text/csv", "DNS_NAT_NEW.csv");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DNS NAT export failed");
            return StatusCode(500, new { error = $"DNS NAT export failed: {ex.Message}" });
        }
    }

    // ── B4: DNS IPv6 per-customer ───────────────────────────────────

    /// <summary>Export IPv6 DNS records as CSV for a specific customer (DNSIPV6_&lt;Customer&gt;.csv)</summary>
    [HttpGet("dns/ipv6/{customerId}")]
    public async Task<IActionResult> ExportDnsIpv6Customer(int customerId, [FromQuery] bool md5 = false)
    {
        try
        {
            var csv = await _dnsExport.ExportIpv6ForCustomer(customerId);
            if (csv == null) return NotFound(new { error = "Customer not found" });

            if (md5) return Ok(new { md5 = _fileService.ComputeMd5(csv) });

            return File(Encoding.UTF8.GetBytes(csv), "text/csv", $"DNSIPV6_{customerId}.csv");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DNS IPv6 export failed for customer {Id}", customerId);
            return StatusCode(500, new { error = $"DNS IPv6 export failed: {ex.Message}" });
        }
    }

    /// <summary>Export all IPv6 DNS records as CSV (DNSIPV6_ALL.csv)</summary>
    [HttpGet("dns/ipv6/all")]
    public async Task<IActionResult> ExportDnsIpv6All([FromQuery] bool md5 = false)
    {
        try
        {
            var csv = await _dnsExport.ExportIpv6All();

            if (md5) return Ok(new { md5 = _fileService.ComputeMd5(csv) });

            return File(Encoding.UTF8.GetBytes(csv), "text/csv", "DNSIPV6_ALL.csv");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DNS IPv6 all export failed");
            return StatusCode(500, new { error = $"DNS IPv6 export failed: {ex.Message}" });
        }
    }

    // ── B5: MD5 standalone endpoints ────────────────────────────────

    /// <summary>Get MD5 hash for DNS CSV export of a specific customer</summary>
    [HttpGet("dns/csv/{customerId}/md5")]
    public async Task<IActionResult> GetDnsCsvCustomerMd5(int customerId)
    {
        var csv = await _dnsExport.ExportCsvForCustomer(customerId);
        if (csv == null) return NotFound(new { error = "Customer not found" });
        return Ok(_fileService.ComputeMd5(csv));
    }

    /// <summary>Get MD5 hash for DNS CSV all-customers export</summary>
    [HttpGet("dns/csv/all/md5")]
    public async Task<IActionResult> GetDnsCsvAllMd5()
    {
        var csv = await _dnsExport.ExportCsvAll();
        return Ok(_fileService.ComputeMd5(csv));
    }

    /// <summary>Get MD5 hash for DNS NAT export</summary>
    [HttpGet("dns/nat/md5")]
    public async Task<IActionResult> GetDnsNatMd5()
    {
        var csv = await _dnsExport.ExportNat();
        return Ok(_fileService.ComputeMd5(csv));
    }

    /// <summary>Get MD5 hash for IPv6 DNS export of a specific customer</summary>
    [HttpGet("dns/ipv6/{customerId}/md5")]
    public async Task<IActionResult> GetDnsIpv6CustomerMd5(int customerId)
    {
        var csv = await _dnsExport.ExportIpv6ForCustomer(customerId);
        if (csv == null) return NotFound(new { error = "Customer not found" });
        return Ok(_fileService.ComputeMd5(csv));
    }

    /// <summary>Get MD5 hash for IPv6 DNS all export</summary>
    [HttpGet("dns/ipv6/all/md5")]
    public async Task<IActionResult> GetDnsIpv6AllMd5()
    {
        var csv = await _dnsExport.ExportIpv6All();
        return Ok(_fileService.ComputeMd5(csv));
    }

    // ── Helper: list exportable customers ───────────────────────────

    /// <summary>List customers with DnsExport=true</summary>
    [HttpGet("dns/customers")]
    public async Task<IActionResult> GetDnsExportCustomers()
    {
        return Ok(await _dnsExport.GetExportableCustomers());
    }

    // ══════════════════════════════════════════════════════════════════
    // ── C2: RADIUS FQDN export ───────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════

    /// <summary>Export RADIUS devices by FQDN (RadiusExport_FQDN.txt)</summary>
    [HttpGet("radius/fqdn")]
    public async Task<IActionResult> ExportRadiusFqdn([FromQuery] bool md5 = false)
    {
        try
        {
            var txt = await _radiusExport.ExportFqdn();

            if (md5) return Ok(new { md5 = _fileService.ComputeMd5(txt) });

            return File(Encoding.UTF8.GetBytes(txt), "text/plain", "RadiusExport_FQDN.txt");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RADIUS FQDN export failed");
            return StatusCode(500, new { error = $"RADIUS FQDN export failed: {ex.Message}" });
        }
    }

    // ── C3: RADIUS MAC export ────────────────────────────────────────

    /// <summary>Export RADIUS devices by MAC address (RadiusExport_MAC.txt)</summary>
    [HttpGet("radius/mac")]
    public async Task<IActionResult> ExportRadiusMac([FromQuery] bool md5 = false)
    {
        try
        {
            var txt = await _radiusExport.ExportMac();

            if (md5) return Ok(new { md5 = _fileService.ComputeMd5(txt) });

            return File(Encoding.UTF8.GetBytes(txt), "text/plain", "RadiusExport_MAC.txt");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RADIUS MAC export failed");
            return StatusCode(500, new { error = $"RADIUS MAC export failed: {ex.Message}" });
        }
    }

    // ── C4: RADIUS MD5 standalone endpoints ──────────────────────────

    /// <summary>Get MD5 hash for RADIUS FQDN export</summary>
    [HttpGet("radius/fqdn/md5")]
    public async Task<IActionResult> GetRadiusFqdnMd5()
    {
        var txt = await _radiusExport.ExportFqdn();
        return Ok(_fileService.ComputeMd5(txt));
    }

    /// <summary>Get MD5 hash for RADIUS MAC export</summary>
    [HttpGet("radius/mac/md5")]
    public async Task<IActionResult> GetRadiusMacMd5()
    {
        var txt = await _radiusExport.ExportMac();
        return Ok(_fileService.ComputeMd5(txt));
    }

    // ── Helper: list RADIUS-exportable customers ─────────────────────

    /// <summary>List customers with RadiusExport=true</summary>
    [HttpGet("radius/customers")]
    public async Task<IActionResult> GetRadiusExportCustomers()
    {
        return Ok(await _radiusExport.GetExportableCustomers());
    }

    // ══════════════════════════════════════════════════════════════════
    // ── D1: Write-to-disk endpoints ───────────────────────────────────
    // ══════════════════════════════════════════════════════════════════

    /// <summary>Write all DNS CSV exports to disk (per-customer + all + NAT + IPv6 + .md5)</summary>
    [HttpPost("dns/write")]
    public async Task<IActionResult> WriteDnsExportsToDisk([FromQuery] string? outputPath)
    {
        var path = outputPath ?? Path.Combine(Path.GetTempPath(), "dns-exports");
        var filesWritten = new List<string>();

        // Per-customer CSVs
        var customers = await _dnsExport.GetExportableCustomers();
        foreach (var customer in customers)
        {
            var csv = await _dnsExport.ExportCsvForCustomer(customer.Id);
            if (csv == null) continue;
            var filename = $"DNS_{customer.Name}.csv";
            await _fileService.WriteExportToDiskAsync(path, filename, csv, gzip: false);
            filesWritten.Add(filename);
        }

        // All-customers
        var csvAll = await _dnsExport.ExportCsvAll();
        await _fileService.WriteExportToDiskAsync(path, "DNS_ALL_Customer.csv", csvAll, gzip: false);
        filesWritten.Add("DNS_ALL_Customer.csv");

        // NAT
        var nat = await _dnsExport.ExportNat();
        await _fileService.WriteExportToDiskAsync(path, "DNS_NAT_NEW.csv", nat, gzip: false);
        filesWritten.Add("DNS_NAT_NEW.csv");

        // IPv6 per-customer
        foreach (var customer in customers)
        {
            var csv = await _dnsExport.ExportIpv6ForCustomer(customer.Id);
            if (csv == null) continue;
            var filename = $"DNSIPV6_{customer.Name}.csv";
            await _fileService.WriteExportToDiskAsync(path, filename, csv, gzip: false);
            filesWritten.Add(filename);
        }

        // IPv6 all
        var ipv6All = await _dnsExport.ExportIpv6All();
        await _fileService.WriteExportToDiskAsync(path, "DNSIPV6_ALL.csv", ipv6All, gzip: false);
        filesWritten.Add("DNSIPV6_ALL.csv");

        return Ok(new { path, files = filesWritten });
    }

    /// <summary>Write RADIUS exports to disk (FQDN + MAC + .md5)</summary>
    [HttpPost("radius/write")]
    public async Task<IActionResult> WriteRadiusExportsToDisk([FromQuery] string? outputPath)
    {
        var path = outputPath ?? Path.Combine(Path.GetTempPath(), "radius-exports");
        var filesWritten = new List<string>();

        var fqdn = await _radiusExport.ExportFqdn();
        await _fileService.WriteExportToDiskAsync(path, "RadiusExport_FQDN.txt", fqdn, gzip: false);
        filesWritten.Add("RadiusExport_FQDN.txt");

        var mac = await _radiusExport.ExportMac();
        await _fileService.WriteExportToDiskAsync(path, "RadiusExport_MAC.txt", mac, gzip: false);
        filesWritten.Add("RadiusExport_MAC.txt");

        return Ok(new { path, files = filesWritten });
    }
}
