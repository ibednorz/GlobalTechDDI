namespace GlobalTechDDI.Api.Models;

public class IpRange
{
    public int Id { get; set; }
    public string Begin { get; set; } = string.Empty;
    public string End { get; set; } = string.Empty;
    public long BeginNorm { get; set; }
    public long EndNorm { get; set; }
    public string? Ipv6Begin { get; set; }
    public string? Ipv6End { get; set; }
    public int IpBandId { get; set; }
    public int IpCount { get; set; }
    public int IpCountFree { get; set; }
    public bool Dynamic { get; set; }
    public int? DhcpLeaseTime { get; set; }
    public string? DhcpDefaultDnsSuffix { get; set; }
    public int? TypeId { get; set; }
    public int? NodeId { get; set; }
    public int? DnsId { get; set; }
    public string? Remark { get; set; }
    public bool Deleted { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? Editor { get; set; }

    public IpBand IpBand { get; set; } = null!;
    public IpRangeType? Type { get; set; }
    public ICollection<IpAddress> IpAddresses { get; set; } = [];
}

public class IpRangeType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
