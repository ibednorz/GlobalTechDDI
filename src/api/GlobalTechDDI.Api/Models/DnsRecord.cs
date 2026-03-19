namespace GlobalTechDDI.Api.Models;

public class DnsRecord
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public int DnsDomainId { get; set; }
    public int RecordTypeId { get; set; }
    public int? Ttl { get; set; }
    public string? Comment { get; set; }
    public bool Deleted { get; set; }
    public DateTime? Timestamp { get; set; }
    public string? Editor { get; set; }

    public DnsDomain? DnsDomain { get; set; }
    public DnsRecordType? RecordType { get; set; }
}

public class DnsRecordType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty; // A, AAAA, PTR, CNAME, MX, TXT, etc.
    public string? Details { get; set; }
}
