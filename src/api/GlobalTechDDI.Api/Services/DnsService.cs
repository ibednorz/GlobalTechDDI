using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Services;

public class DnsService
{
    private readonly AppDbContext _db;

    public DnsService(AppDbContext db) => _db = db;

    // ── Record Validation ──────────────────────────────────────────

    /// <summary>Validate DNS record value based on its type</summary>
    public (bool IsValid, string? Error) ValidateRecord(DnsRecord record, string recordTypeName)
    {
        if (string.IsNullOrWhiteSpace(record.Name))
            return (false, "Record name is required");
        if (string.IsNullOrWhiteSpace(record.Value))
            return (false, "Record value is required");

        // Hostname part validation (Name field) - allow @ for zone apex
        if (record.Name != "@" && record.Name != "*" && !IsValidHostnameLabel(record.Name))
            return (false, "Invalid record name. Use alphanumeric characters, hyphens, dots, or @ for zone apex");

        return recordTypeName.ToUpperInvariant() switch
        {
            "A" => ValidateA(record.Value),
            "AAAA" => ValidateAAAA(record.Value),
            "CNAME" => ValidateFqdn(record.Value, "CNAME target"),
            "PTR" => ValidateFqdn(record.Value, "PTR target"),
            "MX" => ValidateMx(record.Value),
            "TXT" => ValidateTxt(record.Value),
            "NS" => ValidateFqdn(record.Value, "NS target"),
            "SOA" => ValidateSoa(record.Value),
            "SRV" => ValidateSrv(record.Value),
            _ => (true, null)
        };
    }

    private static (bool, string?) ValidateA(string value)
    {
        return IPAddress.TryParse(value, out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
            ? (true, null)
            : (false, "A record value must be a valid IPv4 address (e.g. 192.168.1.1)");
    }

    private static (bool, string?) ValidateAAAA(string value)
    {
        return IPAddress.TryParse(value, out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6
            ? (true, null)
            : (false, "AAAA record value must be a valid IPv6 address");
    }

    private static (bool, string?) ValidateFqdn(string value, string fieldName)
    {
        // FQDN: labels separated by dots, each label 1-63 chars, total max 253
        if (value.Length > 253)
            return (false, $"{fieldName} exceeds maximum length of 253 characters");

        var labels = value.TrimEnd('.').Split('.');
        foreach (var label in labels)
        {
            if (label.Length == 0 || label.Length > 63)
                return (false, $"{fieldName} contains invalid label '{label}'");
            if (!Regex.IsMatch(label, @"^[a-zA-Z0-9]([a-zA-Z0-9-]*[a-zA-Z0-9])?$"))
                return (false, $"{fieldName} contains invalid label '{label}'");
        }
        return (true, null);
    }

    private static (bool, string?) ValidateMx(string value)
    {
        // MX format: "priority hostname" e.g. "10 mail.example.com"
        var parts = value.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
            return (false, "MX record must be in format: priority hostname (e.g. '10 mail.example.com')");
        if (!int.TryParse(parts[0], out var priority) || priority < 0 || priority > 65535)
            return (false, "MX priority must be a number between 0 and 65535");
        return ValidateFqdn(parts[1], "MX target");
    }

    private static (bool, string?) ValidateTxt(string value)
    {
        // TXT: max 255 chars per string, can have multiple strings
        if (string.IsNullOrWhiteSpace(value))
            return (false, "TXT record value cannot be empty");
        return (true, null);
    }

    private static (bool, string?) ValidateSoa(string value)
    {
        // SOA format: "mname rname serial refresh retry expire minimum"
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 7)
            return (false, "SOA record must have: mname rname serial refresh retry expire minimum");
        return (true, null);
    }

    private static (bool, string?) ValidateSrv(string value)
    {
        // SRV format: "priority weight port target"
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 4)
            return (false, "SRV record must be in format: priority weight port target");
        if (!int.TryParse(parts[0], out _) || !int.TryParse(parts[1], out _) || !int.TryParse(parts[2], out var port))
            return (false, "SRV priority, weight, and port must be numbers");
        if (port < 0 || port > 65535)
            return (false, "SRV port must be between 0 and 65535");
        return ValidateFqdn(parts[3], "SRV target");
    }

    private static bool IsValidHostnameLabel(string name)
    {
        // Allow dotted names (subdomains), wildcards, underscores (for SRV _service._proto)
        return Regex.IsMatch(name, @"^[a-zA-Z0-9_*]([a-zA-Z0-9_.-]*[a-zA-Z0-9_])?$");
    }

    // ── Domain Uniqueness ──────────────────────────────────────────

    public async Task<bool> IsDomainUnique(string domain, int? customerId, int? excludeId = null)
    {
        var query = _db.DnsDomains
            .Where(d => d.Domain == domain && d.CustomerId == customerId);
        if (excludeId.HasValue)
            query = query.Where(d => d.Id != excludeId.Value);
        return !await query.AnyAsync();
    }

    // ── Zone File Export (BIND format) ─────────────────────────────

    public async Task<string?> ExportZoneFile(int domainId)
    {
        var domain = await _db.DnsDomains
            .Include(d => d.Records.Where(r => !r.Deleted))
                .ThenInclude(r => r.RecordType)
            .FirstOrDefaultAsync(d => d.Id == domainId);

        if (domain == null) return null;

        var sb = new StringBuilder();
        sb.AppendLine($"; Zone file for {domain.Domain}");
        sb.AppendLine($"; Exported from GlobalTech DDI at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine($"$ORIGIN {domain.Domain}.");
        sb.AppendLine("$TTL 3600");
        sb.AppendLine();

        // SOA first
        var soaRecords = domain.Records.Where(r => r.RecordType.Name == "SOA").ToList();
        foreach (var rec in soaRecords)
        {
            sb.AppendLine($"{FormatName(rec.Name)}\t{rec.Ttl ?? 3600}\tIN\tSOA\t{rec.Value}");
        }

        // NS records
        var nsRecords = domain.Records.Where(r => r.RecordType.Name == "NS").ToList();
        foreach (var rec in nsRecords)
        {
            sb.AppendLine($"{FormatName(rec.Name)}\t{rec.Ttl ?? 3600}\tIN\tNS\t{rec.Value}.");
        }

        if (soaRecords.Count > 0 || nsRecords.Count > 0)
            sb.AppendLine();

        // All other records grouped by type
        var otherRecords = domain.Records
            .Where(r => r.RecordType.Name != "SOA" && r.RecordType.Name != "NS")
            .OrderBy(r => r.RecordType.Name)
            .ThenBy(r => r.Name);

        foreach (var rec in otherRecords)
        {
            var value = rec.RecordType.Name switch
            {
                "MX" => rec.Value, // already has priority + hostname
                "TXT" => $"\"{rec.Value}\"",
                "CNAME" or "PTR" => $"{rec.Value}.",
                _ => rec.Value
            };

            var ttl = rec.Ttl ?? 3600;
            var comment = string.IsNullOrEmpty(rec.Comment) ? "" : $" ; {rec.Comment}";
            sb.AppendLine($"{FormatName(rec.Name)}\t{ttl}\tIN\t{rec.RecordType.Name}\t{value}{comment}");
        }

        return sb.ToString();
    }

    private static string FormatName(string name) => name == "@" ? "@" : name;

    // ── DNS Search ─────────────────────────────────────────────────

    public async Task<DnsSearchResult> GlobalSearch(string query)
    {
        var result = new DnsSearchResult();
        if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
            return result;

        var q = query.Trim();

        // Search domains
        result.Domains = await _db.DnsDomains
            .Include(d => d.Customer)
            .Where(d => d.Domain.Contains(q) || (d.Details != null && d.Details.Contains(q)))
            .Take(50)
            .ToListAsync();

        // Search records (name, value)
        result.Records = await _db.DnsRecords
            .Include(r => r.RecordType)
            .Include(r => r.DnsDomain)
            .Where(r => r.Name.Contains(q) || r.Value.Contains(q))
            .Take(50)
            .ToListAsync();

        return result;
    }

    // ── PTR Auto-generation ────────────────────────────────────────

    /// <summary>Generate PTR record name from an IPv4 address for a reverse zone</summary>
    public static string GeneratePtrName(string ipAddress)
    {
        var octets = ipAddress.Split('.');
        if (octets.Length != 4) return ipAddress;
        // Reverse the octets: 192.168.1.10 → 10.1.168.192.in-addr.arpa
        Array.Reverse(octets);
        return string.Join(".", octets) + ".in-addr.arpa";
    }

    /// <summary>Suggest DNS records based on IP assignments in IPAM</summary>
    public async Task<List<DnsSuggestion>> GetSuggestionsFromIpam(int domainId)
    {
        var domain = await _db.DnsDomains.FindAsync(domainId);
        if (domain == null) return [];

        // Find hostnames linked to this domain that don't have DNS records yet
        var hostnames = await _db.Hostnames
            .Include(h => h.DnsDomain)
            .Where(h => h.DnsDomainId == domainId)
            .ToListAsync();

        var existingRecordNames = (await _db.DnsRecords
            .Where(r => r.DnsDomainId == domainId)
            .Select(r => r.Name.ToLower())
            .ToListAsync())
            .ToHashSet();

        var suggestions = new List<DnsSuggestion>();

        foreach (var hostname in hostnames)
        {
            if (existingRecordNames.Contains(hostname.Name.ToLower()))
                continue;

            // Find IP address via DeviceInterface
            var iface = await _db.DeviceInterfaces
                .Include(i => i.IpAddress)
                .FirstOrDefaultAsync(i => i.HostnameId == hostname.Id);

            if (iface?.IpAddress != null)
            {
                suggestions.Add(new DnsSuggestion
                {
                    RecordType = "A",
                    Name = hostname.Name,
                    Value = iface.IpAddress.Address,
                    Source = $"Device interface (IP: {iface.IpAddress.Address})"
                });
            }
        }

        return suggestions;
    }
}

// ── DTOs ───────────────────────────────────────────────────────────

public class DnsSearchResult
{
    public List<DnsDomain> Domains { get; set; } = [];
    public List<DnsRecord> Records { get; set; } = [];
}

public class DnsSuggestion
{
    public string RecordType { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
}
