namespace GlobalTechDDI.Api.Models;

public class DdnsZone
{
    public int Id { get; set; }
    public int? CustomerId { get; set; }
    public bool IsReverseZone { get; set; }
    public int? ForwardDomainId { get; set; }
    public string? ReverseOctetC { get; set; }
    public string? ReverseOctetB { get; set; }
    public string? ReverseOctetA { get; set; }
    public bool UpdatesEnabled { get; set; }
    public int? KeyId { get; set; }
    public int? Ttl { get; set; }
    public string? DomainType { get; set; }
    public bool ExportEnabled { get; set; }
    public bool Deleted { get; set; }

    public Customer? Customer { get; set; }
    public DnsDomain? ForwardDomain { get; set; }
    public DdnsKey? Key { get; set; }
}

public class DdnsKey
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Algorithm { get; set; } = "HMAC-MD5";
    public string Secret { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public bool Deleted { get; set; }
    public string? Editor { get; set; }

    public Customer? Customer { get; set; }
}
