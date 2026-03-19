namespace GlobalTechDDI.Api.Models;

public class DnsDomain
{
    public int Id { get; set; }
    public string Domain { get; set; } = string.Empty;
    public string? Details { get; set; }
    public int? NodeId { get; set; }
    public int? CustomerId { get; set; }
    public bool IsDefault { get; set; }
    public int? DdnsDomainTypeId { get; set; }
    public int? DdnsKeyId { get; set; }
    public string? IpAddress { get; set; }
    public bool IsIpv6 { get; set; }
    public bool Deleted { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? Editor { get; set; }

    public Node? Node { get; set; }
    public Customer? Customer { get; set; }
    public DdnsKey? DdnsKey { get; set; }
    public ICollection<DnsRecord> Records { get; set; } = [];
}
