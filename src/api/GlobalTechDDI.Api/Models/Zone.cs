namespace GlobalTechDDI.Api.Models;

public class Zone
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? NodeId { get; set; }
    public int? CustomerId { get; set; }
    public bool Dns { get; set; }
    public bool Dhcp { get; set; }
    public bool DhcpExport { get; set; }
    public string? AclFile { get; set; }
    public bool Deleted { get; set; }

    public Node? Node { get; set; }
    public Customer? Customer { get; set; }
    public ICollection<IpBand> IpBands { get; set; } = [];
}
