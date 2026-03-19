namespace GlobalTechDDI.Api.Models;

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? KdIdent { get; set; }
    public bool RadiusExport { get; set; }
    public bool DnsExport { get; set; }
    public bool DhcpExport { get; set; }
    public int? DefaultZoneId { get; set; }

    public ICollection<Node> Nodes { get; set; } = [];
    public ICollection<RoutingDomain> RoutingDomains { get; set; } = [];
    public ICollection<DnsDomain> DnsDomains { get; set; } = [];
}
