namespace GlobalTechDDI.Api.Models;

public class RadiusMapping
{
    public int Id { get; set; }
    public int? ZoneId { get; set; }
    public string? RadiusZone { get; set; }
    public string? DefaultVlanName { get; set; }
    public int? Priority { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? Editor { get; set; }

    public Zone? Zone { get; set; }
}
