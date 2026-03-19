namespace GlobalTechDDI.Api.Services;

/// <summary>
/// Result of an export task execution.
/// </summary>
public class ExportTaskResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string> FilesWritten { get; set; } = [];
    public string? OutputPath { get; set; }
}

/// <summary>
/// Interface for export task handlers. Each export type (DHCP, DNS, RADIUS)
/// implements this to handle scheduled and on-demand export execution.
/// </summary>
public interface IExportTaskHandler
{
    /// <summary>
    /// The task type identifier matching ScheduledTask.TaskType (e.g. "DhcpExport", "DnsExport", "RadiusExport").
    /// </summary>
    string TaskType { get; }

    /// <summary>
    /// Execute the export task. Config is the JSON from ScheduledTask.Config.
    /// </summary>
    Task<ExportTaskResult> ExecuteAsync(string? configJson, CancellationToken ct = default);
}
