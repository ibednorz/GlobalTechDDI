namespace GlobalTechDDI.Api.Models;

public class Vlan
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? Number { get; set; }
    public string? Description { get; set; }
    public int? ZoneId { get; set; }
    public int? NodeId { get; set; }
    public int? CustomerId { get; set; }
    public int? TypeId { get; set; }
    public int? ServiceId { get; set; }
    public bool Deleted { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? Editor { get; set; }

    public Zone? Zone { get; set; }
    public Node? Node { get; set; }
    public Customer? Customer { get; set; }
    public VlanType? Type { get; set; }
    public VlanService? Service { get; set; }
}

public class VlanType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class VlanService
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
