namespace GlobalTechDDI.Api.Models;

public class IpAddress
{
    public int Id { get; set; }
    public string Address { get; set; } = string.Empty;
    public long AddressNorm { get; set; }
    public string? Ipv6Address { get; set; }
    public int? IpRangeId { get; set; }
    public bool Registered { get; set; }
    public string? Remark { get; set; }
    public int? ParentId { get; set; }
    public bool Deleted { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? Editor { get; set; }

    public IpRange? IpRange { get; set; }
    public IpAddress? Parent { get; set; }
}
