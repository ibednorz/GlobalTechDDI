namespace GlobalTechDDI.Api.Models;

public class IpBand
{
    public int Id { get; set; }
    public string IpAddress { get; set; } = string.Empty;
    public int NetworkId { get; set; }
    public int Cidr { get; set; }
    public string? Gateway { get; set; }
    public string? Broadcast { get; set; }
    public int IpCount { get; set; }
    public int? ZoneId { get; set; }
    public int? LocationId { get; set; }
    public string? Vlan { get; set; }
    public int? VlanId { get; set; }
    public bool Deleted { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? Editor { get; set; }

    // DHCP
    public int? DhcpMainServerId { get; set; }
    public int? DhcpBackupServerId { get; set; }
    public int? DhcpLeaseTime { get; set; }
    public int? DhcpRenewal { get; set; }
    public int? DhcpRebinding { get; set; }
    public int? DhcpArpCache { get; set; }
    public string? DhcpPriDns { get; set; }
    public string? DhcpSecDns { get; set; }
    public string? DhcpDnsSuffix { get; set; }
    public int? DdnsKeyId { get; set; }
    public int? SharedNetworkId { get; set; }
    public int? FailoverId { get; set; }

    public Network Network { get; set; } = null!;
    public Zone? Zone { get; set; }
    public DhcpServer? DhcpMainServer { get; set; }
    public DhcpServer? DhcpBackupServer { get; set; }
    public SharedNetwork? SharedNetwork { get; set; }
    public DhcpFailover? Failover { get; set; }
    public DdnsKey? DdnsKey { get; set; }
    public ICollection<IpRange> IpRanges { get; set; } = [];
    public ICollection<DhcpIpBandParameterSet> DhcpParameterSets { get; set; } = [];
}
