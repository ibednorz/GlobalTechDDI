namespace GlobalTechDDI.Api.Models;

public class ConnectivityTemplate
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? TemplateConfig { get; set; }    // JSON config
    public int? CustomerId { get; set; }
    public bool Deleted { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? Editor { get; set; }

    public Customer? Customer { get; set; }
}
