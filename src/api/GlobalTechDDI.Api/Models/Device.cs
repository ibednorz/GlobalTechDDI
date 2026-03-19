namespace GlobalTechDDI.Api.Models;

public class Device
{
    public int Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public string? SerialNo { get; set; }
    public int? TypeId { get; set; }
    public int? NodeId { get; set; }
    public int? LocationId { get; set; }
    public int? ParentId { get; set; }
    public string? AuthType { get; set; }
    public string? ContactEmail { get; set; }
    public bool Deleted { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? Editor { get; set; }

    public DeviceType? Type { get; set; }
    public Node? Node { get; set; }
    public Device? Parent { get; set; }
    public ICollection<DeviceInterface> Interfaces { get; set; } = [];
}

public class DeviceType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Category { get; set; }
}

public class DeviceInterface
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public int? MacAddressId { get; set; }
    public int? IpAddressId { get; set; }
    public int? HostnameId { get; set; }
    public int? ZoneId { get; set; }
    public int? CustomerId { get; set; }
    public bool ZoneMaster { get; set; }
    public DateTime? Timestamp { get; set; }
    public DateTime? Expires { get; set; }
    public bool Deleted { get; set; }

    public Device Device { get; set; } = null!;
    public MacAddress? MacAddress { get; set; }
    public IpAddress? IpAddress { get; set; }
    public Hostname? Hostname { get; set; }
    public Zone? Zone { get; set; }
    public Customer? Customer { get; set; }
}

public class MacAddress
{
    public int Id { get; set; }
    public string Address { get; set; } = string.Empty;
    public string? RegisteredBy { get; set; }
    public int? CustomerId { get; set; }
    public bool Deleted { get; set; }
}

public class Hostname
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? DnsDomainId { get; set; }
    public bool Primary { get; set; }
    public int? ARecordId { get; set; }
    public bool Deleted { get; set; }

    public DnsDomain? DnsDomain { get; set; }
}
