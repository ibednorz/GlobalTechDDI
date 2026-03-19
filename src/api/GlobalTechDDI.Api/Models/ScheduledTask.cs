namespace GlobalTechDDI.Api.Models;

public class ScheduledTask
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TaskType { get; set; } = string.Empty;   // DhcpExport, DnsExport, IpUtilization
    public string? CronExpression { get; set; }
    public bool Enabled { get; set; } = true;
    public DateTime? LastRun { get; set; }
    public DateTime? NextRun { get; set; }
    public string Status { get; set; } = "Idle";           // Idle, Running, Success, Failed
    public string? LastResult { get; set; }
    public string? Config { get; set; }                     // JSON config
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
}
