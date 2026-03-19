using System.Text.Json;

namespace GlobalTechDDI.Api.Services;

/// <summary>
/// Config JSON schema for RadiusExport scheduled task.
/// </summary>
public class RadiusExportTaskConfig
{
    /// <summary>Override output path. If null, uses ExportSettings:RadiusOutputPath from appsettings.</summary>
    public string? OutputPath { get; set; }
}

/// <summary>
/// Handles RadiusExport scheduled tasks: generates RadiusExport_FQDN.txt and RadiusExport_MAC.txt
/// and writes to disk with .md5 checksums.
/// </summary>
public class RadiusExportTaskHandler : IExportTaskHandler
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ExportFileService _fileService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<RadiusExportTaskHandler> _logger;

    public string TaskType => "RadiusExport";

    public RadiusExportTaskHandler(
        IServiceScopeFactory scopeFactory,
        ExportFileService fileService,
        IConfiguration configuration,
        ILogger<RadiusExportTaskHandler> logger)
    {
        _scopeFactory = scopeFactory;
        _fileService = fileService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<ExportTaskResult> ExecuteAsync(string? configJson, CancellationToken ct = default)
    {
        var config = !string.IsNullOrEmpty(configJson)
            ? JsonSerializer.Deserialize<RadiusExportTaskConfig>(configJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            : new RadiusExportTaskConfig();
        config ??= new RadiusExportTaskConfig();

        var outputPath = config.OutputPath
            ?? _configuration["ExportSettings:RadiusOutputPath"]
            ?? Path.Combine(Path.GetTempPath(), "radius-exports");

        using var scope = _scopeFactory.CreateScope();
        var radiusExport = scope.ServiceProvider.GetRequiredService<RadiusExportService>();

        var filesWritten = new List<string>();

        try
        {
            _logger.LogInformation("Generating RADIUS exports to {Path}", outputPath);

            // FQDN export
            ct.ThrowIfCancellationRequested();
            var fqdn = await radiusExport.ExportFqdn();
            await _fileService.WriteExportToDiskAsync(outputPath, "RadiusExport_FQDN.txt", fqdn, gzip: false);
            filesWritten.Add("RadiusExport_FQDN.txt");

            // MAC export
            ct.ThrowIfCancellationRequested();
            var mac = await radiusExport.ExportMac();
            await _fileService.WriteExportToDiskAsync(outputPath, "RadiusExport_MAC.txt", mac, gzip: false);
            filesWritten.Add("RadiusExport_MAC.txt");

            _logger.LogInformation("RADIUS export completed, {Count} file(s) written", filesWritten.Count);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RADIUS export failed");
            return new ExportTaskResult
            {
                Success = false,
                Message = $"RADIUS export failed: {ex.Message}",
                FilesWritten = filesWritten,
                OutputPath = outputPath
            };
        }

        return new ExportTaskResult
        {
            Success = true,
            Message = $"RADIUS export completed, {filesWritten.Count} file(s) written.",
            FilesWritten = filesWritten,
            OutputPath = outputPath
        };
    }
}
