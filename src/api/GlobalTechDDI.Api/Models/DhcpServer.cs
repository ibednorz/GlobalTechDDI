namespace GlobalTechDDI.Api.Models;

public class DhcpServer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? Description { get; set; }
    public int? NodeId { get; set; }
    public int? CustomerId { get; set; }
    public int? ExportId { get; set; }
    public bool Deleted { get; set; }

    public Node? Node { get; set; }
    public Customer? Customer { get; set; }
    public DhcpExport? Export { get; set; }
    public ICollection<DhcpServerParameterSet> ParameterSets { get; set; } = [];
}

public class DhcpFailover
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? PrimaryServerId { get; set; }
    public int? SecondaryServerId { get; set; }
    public int MaxResponseDelay { get; set; } = 60;
    public int MaxUnackedUpdates { get; set; } = 10;
    public int McltSeconds { get; set; } = 3600;
    public int SplitRatio { get; set; } = 254;
    public int? AutoPartnerDown { get; set; } = 300;
    public int LoadBalanceMaxSeconds { get; set; } = 3;
    public int Port { get; set; } = 647;
    public int PeerPort { get; set; } = 647;
    public bool IsWindows { get; set; }
    public string? PrefaceText { get; set; }
    public bool Deleted { get; set; }

    public DhcpServer? PrimaryServer { get; set; }
    public DhcpServer? SecondaryServer { get; set; }
    public ICollection<DhcpFailoverParameterSet> ParameterSets { get; set; } = [];
    public ICollection<SharedNetwork> SharedNetworks { get; set; } = [];
    public ICollection<IpBand> IpBands { get; set; } = [];
}

public class SharedNetwork
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? CustomerId { get; set; }
    public int? FailoverId { get; set; }
    public int? NodeId { get; set; }
    public bool Deleted { get; set; }

    public Customer? Customer { get; set; }
    public DhcpFailover? Failover { get; set; }
    public ICollection<IpBand> IpBands { get; set; } = [];
}

// DHCP Parameter (e.g. default-lease-time, max-lease-time)
public class DhcpParameter
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Value { get; set; }
    public string? Description { get; set; }
    public bool MultiUsed { get; set; }
    public int? CustomerId { get; set; }

    public Customer? Customer { get; set; }
}

// DHCP Option (e.g. option routers, option domain-name)
public class DhcpOption
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Code { get; set; }
    public string? Description { get; set; }
    public string? Type { get; set; }
    public bool IsUserDefined { get; set; }
    public int? CustomerId { get; set; }

    public Customer? Customer { get; set; }
    public ICollection<DhcpSubOption> SubOptions { get; set; } = [];
}

// DHCP SubOption
public class DhcpSubOption
{
    public int Id { get; set; }
    public int OptionId { get; set; }
    public int Number { get; set; }
    public string? Type { get; set; }
    public string? Value { get; set; }

    public DhcpOption Option { get; set; } = null!;
}

// Parameter Set — groups parameters and options together (reusable)
public class DhcpParameterSet
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsOptionSet { get; set; } // false=parameter set, true=option set
    public int? CustomerId { get; set; }
    public int? TypeId { get; set; }
    public bool Deleted { get; set; }

    public Customer? Customer { get; set; }
    public DhcpParameterSetType? SetType { get; set; }
    public ICollection<DhcpParameterSetParam> Params { get; set; } = [];
    public ICollection<DhcpParameterSetOption> Options { get; set; } = [];
}

public class DhcpParameterSetType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

// Junction: ParameterSet ↔ Parameter (with override value)
public class DhcpParameterSetParam
{
    public int Id { get; set; }
    public int ParameterSetId { get; set; }
    public int ParameterId { get; set; }
    public string? Value { get; set; } // override value

    public DhcpParameterSet ParameterSet { get; set; } = null!;
    public DhcpParameter Parameter { get; set; } = null!;
}

// Junction: ParameterSet ↔ Option (with value and condition)
public class DhcpParameterSetOption
{
    public int Id { get; set; }
    public int ParameterSetId { get; set; }
    public int OptionId { get; set; }
    public string? Value { get; set; }
    public string? Condition { get; set; }

    public DhcpParameterSet ParameterSet { get; set; } = null!;
    public DhcpOption Option { get; set; } = null!;
}

// DHCP Export configuration
public class DhcpExport
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ProcessName { get; set; }
    public string? FlagName { get; set; }
    public string? OutputPath { get; set; }
    public string? LogFilePath { get; set; }
    public string? ExportFormat { get; set; }
    public bool DdnsUpdates { get; set; }
    public bool DoForwardUpdates { get; set; }
    public bool DoReverseUpdates { get; set; }
    public int? DefaultDnsPrimaryServerId { get; set; }
    public int? DefaultDnsSecondaryServerId { get; set; }
    public int? DdnsKeyId { get; set; }
    public int? CustomerId { get; set; }
    public bool Deleted { get; set; }

    public Customer? Customer { get; set; }
    public DdnsKey? DdnsKey { get; set; }
    public ICollection<DhcpExportParameterSet> ParameterSets { get; set; } = [];
}

// Junction: Export ↔ ParameterSet
public class DhcpExportParameterSet
{
    public int Id { get; set; }
    public int ExportId { get; set; }
    public int ParameterSetId { get; set; }

    public DhcpExport Export { get; set; } = null!;
    public DhcpParameterSet ParameterSet { get; set; } = null!;
}

// Junction: Server ↔ ParameterSet
public class DhcpServerParameterSet
{
    public int Id { get; set; }
    public int ServerId { get; set; }
    public int ParameterSetId { get; set; }

    public DhcpServer Server { get; set; } = null!;
    public DhcpParameterSet ParameterSet { get; set; } = null!;
}

// Junction: Failover ↔ ParameterSet
public class DhcpFailoverParameterSet
{
    public int Id { get; set; }
    public int FailoverId { get; set; }
    public int ParameterSetId { get; set; }

    public DhcpFailover Failover { get; set; } = null!;
    public DhcpParameterSet ParameterSet { get; set; } = null!;
}

// Junction: IpBand ↔ ParameterSet
public class DhcpIpBandParameterSet
{
    public int Id { get; set; }
    public int IpBandId { get; set; }
    public int ParameterSetId { get; set; }

    public IpBand IpBand { get; set; } = null!;
    public DhcpParameterSet ParameterSet { get; set; } = null!;
}
