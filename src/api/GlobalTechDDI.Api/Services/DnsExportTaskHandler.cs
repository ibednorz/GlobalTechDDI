using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;

namespace GlobalTechDDI.Api.Services;

/// <summary>
/// Config JSON schema for DnsExport scheduled task.
/// </summary>
public class DnsExportTaskConfig
{
    /// <summary>Override output path. If null, uses ExportSettings:DnsOutputPath from appsettings.</summary>
    public string? OutputPath { get; set; }

    /// <summary>Export types to generate. Default: all (Csv, Nat, Ipv6).</summary>
    public string[]? ExportTypes { get; set; }
}

/// <summary>
/// Handles DnsExport scheduled tasks: generates CSV files per-customer, all-customers, NAT, IPv6
/// and writes to disk with .md5 checksums.
/// </summary>
public class DnsExportTaskHandler : IExportTaskHandler
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ExportFileService _fileService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DnsExportTaskHandler> _logger;

    public string TaskType => "DnsExport";

    public DnsExportTaskHandler(
        IServiceScopeFactory scopeFactory,
        ExportFileService fileService,
        IConfiguration configuration,
        ILogger<DnsExportTaskHandler> logger)
    {
        _scopeFactory = scopeFactory;
        _fileService = fileService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<ExportTaskResult> ExecuteAsync(string? configJson, CancellationToken ct = default)
    {
        var config = !string.IsNullOrEmpty(configJson)
            ? JsonSerializer.Deserialize<DnsExportTaskConfig>(configJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            : new DnsExportTaskConfig();
        config ??= new DnsExportTaskConfig();

        var outputPath = config.OutputPath
            ?? _configuration["ExportSettings:DnsOutputPath"]
            ?? Path.Combine(Path.GetTempPath(), "dns-exports");

        var exportTypes = config.ExportTypes ?? new[] { "Csv", "Nat", "Ipv6" };

        using var scope = _scopeFactory.CreateScope();
        var dnsExport = scope.ServiceProvider.GetRequiredService<DnsExportService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var filesWritten = new List<string>();
        var errors = new List<string>();

        try
        {
            // Get exportable customers
            var customers = await db.Customers
                .Where(c => c.DnsExport)
                .OrderBy(c => c.Name)
                .ToListAsync(ct);

            // ── CSV per-customer ────────────────────────────────────
            if (exportTypes.Contains("Csv", StringComparer.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Generating DNS CSV exports for {Count} customers", customers.Count);

                foreach (var customer in customers)
                {
                    ct.ThrowIfCancellationRequested();

                    var csv = await dnsExport.ExportCsvForCustomer(customer.Id);
                    if (csv == null) continue;

                    var filename = $"DNS_{customer.Name}.csv";
                    await _fileService.WriteExportToDiskAsync(outputPath, filename, csv, gzip: false);
                    filesWritten.Add(filename);
                }

                // All-customers combined
                var csvAll = await dnsExport.ExportCsvAll();
                await _fileService.WriteExportToDiskAsync(outputPath, "DNS_ALL_Customer.csv", csvAll, gzip: false);
                filesWritten.Add("DNS_ALL_Customer.csv");
            }

            // ── NAT format ──────────────────────────────────────────
            if (exportTypes.Contains("Nat", StringComparer.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Generating DNS NAT export");
                ct.ThrowIfCancellationRequested();

                var nat = await dnsExport.ExportNat();
                await _fileService.WriteExportToDiskAsync(outputPath, "DNS_NAT_NEW.csv", nat, gzip: false);
                filesWritten.Add("DNS_NAT_NEW.csv");
            }

            // ── IPv6 per-customer ───────────────────────────────────
            if (exportTypes.Contains("Ipv6", StringComparer.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Generating DNS IPv6 exports for {Count} customers", customers.Count);

                foreach (var customer in customers)
                {
                    ct.ThrowIfCancellationRequested();

                    var csv = await dnsExport.ExportIpv6ForCustomer(customer.Id);
                    if (csv == null) continue;

                    var filename = $"DNSIPV6_{customer.Name}.csv";
                    await _fileService.WriteExportToDiskAsync(outputPath, filename, csv, gzip: false);
                    filesWritten.Add(filename);
                }

                // IPv6 all-customers
                var ipv6All = await dnsExport.ExportIpv6All();
                await _fileService.WriteExportToDiskAsync(outputPath, "DNSIPV6_ALL.csv", ipv6All, gzip: false);
                filesWritten.Add("DNSIPV6_ALL.csv");
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DNS export failed");
            errors.Add(ex.Message);
        }

        var success = errors.Count == 0;
        return new ExportTaskResult
        {
            Success = success,
            Message = success
                ? $"DNS export completed, {filesWritten.Count} file(s) written."
                : $"DNS export failed: {string.Join("; ", errors)}",
            FilesWritten = filesWritten,
            OutputPath = outputPath
        };
    }
}
