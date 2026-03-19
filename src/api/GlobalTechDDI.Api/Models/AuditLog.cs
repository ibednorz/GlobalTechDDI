namespace GlobalTechDDI.Api.Models;

public class AuditLog
{
    public long Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string Operation { get; set; } = string.Empty; // Create, Update, Delete
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? ChangedProperties { get; set; }
    public int? UserId { get; set; }
    public string? Username { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
