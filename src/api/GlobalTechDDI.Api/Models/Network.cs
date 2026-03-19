namespace GlobalTechDDI.Api.Models;

public class Network
{
    public int Id { get; set; }
    public string IpAddress { get; set; } = string.Empty;
    public string? Ipv6Address { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public int? RoutingDomainId { get; set; }
    public int Cidr { get; set; }
    public int? AdminAreaId { get; set; }
    public int? StatusId { get; set; }
    public long BeginNorm { get; set; }
    public long EndNorm { get; set; }
    public bool Deleted { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? Editor { get; set; }

    public RoutingDomain? RoutingDomain { get; set; }
    public ICollection<IpBand> IpBands { get; set; } = [];
}
