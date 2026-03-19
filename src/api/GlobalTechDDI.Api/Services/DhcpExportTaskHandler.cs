using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;

namespace GlobalTechDDI.Api.Services;

/// <summary>
/// Config JSON schema for DhcpExport scheduled task.
/// If empty/null, exports all enabled DHCP servers that have an Export configured.
/// </summary>
public class DhcpExportTaskConfig
{
    /// <summary>Specific server IDs to export. If empty, exports all servers with Export configured.</summary>
    public int[]? ServerIds { get; set; }

    /// <summary>Override output path. If null, uses DhcpExport.OutputPath for each server.</summary>
    public string? OutputPath { get; set; }

    /// <summary>Whether to run the configured ProcessName after export. Default true.</summary>
    public bool RunProcess { get; set; } = true;
}

/// <summary>
/// Handles DhcpExport scheduled tasks: generates dhcpd.conf.gz + .nwl + .flag + .md5 for each server,
/// writes to disk, and optionally runs the configured post-export process.
/// </summary>
public class DhcpExportTaskHandler : IExportTaskHandler
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ExportFileService _fileService;
    private readonly ILogger<DhcpExportTaskHandler> _logger;

    public string TaskType => "DhcpExport";

    public DhcpExportTaskHandler(
        IServiceScopeFactory scopeFactory,
        ExportFileService fileService,
        ILogger<DhcpExportTaskHandler> logger)
    {
        _scopeFactory = scopeFactory;
        _fileService = fileService;
        _logger = logger;
    }

    public async Task<ExportTaskResult> ExecuteAsync(string? configJson, CancellationToken ct = default)
    {
        var config = !string.IsNullOrEmpty(configJson)
            ? JsonSerializer.Deserialize<DhcpExportTaskConfig>(configJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            : new DhcpExportTaskConfig();
        config ??= new DhcpExportTaskConfig();

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var dhcp = scope.ServiceProvider.GetRequiredService<DhcpService>();

        // Determine which servers to export
        var baseQuery = db.DhcpServers
            .Where(s => !s.Deleted && s.ExportId != null);

        if (config.ServerIds is { Length: > 0 })
            baseQuery = baseQuery.Where(s => config.ServerIds.Contains(s.Id));

        var servers = await baseQuery
            .Include(s => s.Export)
            .ToListAsync(ct);

        if (servers.Count == 0)
            return new ExportTaskResult { Success = true, Message = "No DHCP servers with export configuration found." };

        var filesWritten = new List<string>();
        var errors = new List<string>();

        foreach (var server in servers)
        {
            try
            {
                ct.ThrowIfCancellationRequested();

                var outputPath = config.OutputPath ?? server.Export?.OutputPath;
                if (string.IsNullOrEmpty(outputPath))
                {
                    _logger.LogWarning("Server {Name} (ID={Id}) has no OutputPath configured, skipping", server.Name, server.Id);
                    errors.Add($"Server {server.Name}: no OutputPath configured");
                    continue;
                }

                _logger.LogInformation("Exporting DHCP config for server {Name} to {Path}", server.Name, outputPath);

                // Generate dhcpd.conf
                var configContent = await dhcp.GenerateConfigAsync(server.Id);
                var confFilename = $"dhcpd.{server.Name}.conf";

                await _fileService.WriteExportToDiskAsync(outputPath, confFilename, configContent, gzip: true);
                filesWritten.Add($"{confFilename}.gz");

                // Generate NWL
                var nwl = await dhcp.GenerateNwlAsync(server.Id);
                if (!string.IsNullOrEmpty(nwl))
                {
                    var nwlFilename = server.Export?.Name != null
                        ? $"{server.Export.Name}.nwl"
                        : $"{server.Name}.nwl";
                    await _fileService.WriteExportToDiskAsync(outputPath, nwlFilename, nwl, gzip: false);
                    filesWritten.Add(nwlFilename);
                }

                // Run post-export process if configured
                if (config.RunProcess && !string.IsNullOrEmpty(server.Export?.ProcessName))
                {
                    await RunProcessAsync(server.Export.ProcessName, outputPath, ct);
                }

                _logger.LogInformation("DHCP export completed for server {Name}", server.Name);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to export DHCP config for server {Name}", server.Name);
                errors.Add($"Server {server.Name}: {ex.Message}");
            }
        }

        var success = errors.Count == 0;
        var message = success
            ? $"Exported {servers.Count} server(s), {filesWritten.Count} file(s) written."
            : $"Exported with {errors.Count} error(s): {string.Join("; ", errors)}";

        return new ExportTaskResult
        {
            Success = success,
            Message = message,
            FilesWritten = filesWritten,
            OutputPath = config.OutputPath
        };
    }

    private async Task RunProcessAsync(string processName, string workingDir, CancellationToken ct)
    {
        _logger.LogInformation("Running post-export process: {Process}", processName);

        try
        {
            using var process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = processName,
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            process.Start();
            await process.WaitForExitAsync(ct);

            if (process.ExitCode != 0)
            {
                var stderr = await process.StandardError.ReadToEndAsync(ct);
                _logger.LogWarning("Post-export process {Process} exited with code {Code}: {Error}",
                    processName, process.ExitCode, stderr);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to run post-export process {Process}", processName);
        }
    }
}
