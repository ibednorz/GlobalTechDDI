namespace GlobalTechDDI.Api.Models;

public class ImportJob
{
    public int Id { get; set; }
    public string ImportType { get; set; } = string.Empty;   // Device, Network, ACLVlan
    public string? Filename { get; set; }
    public string Status { get; set; } = "Pending";          // Pending, Processing, Completed, Failed
    public string? Initiator { get; set; }
    public int SuccessCount { get; set; }
    public int ErrorCount { get; set; }
    public string? ErrorDetails { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
