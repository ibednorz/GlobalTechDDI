using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;

namespace GlobalTechDDI.Api.Services;

/// <summary>
/// DNS CSV export service — generates CSV exports matching the original GlobalTech format.
/// Format: lhs;[ttl];;rectype;;rhs;;CustomerName (header: DNSRecord)
/// </summary>
public class DnsExportService
{
    private readonly AppDbContext _db;

    public DnsExportService(AppDbContext db) => _db = db;

    // ── B1: DNS CSV per-customer ────────────────────────────────────

    public async Task<string?> ExportCsvForCustomer(int customerId)
    {
        var customer = await _db.Customers.FindAsync(customerId);
        if (customer == null) return null;

        var records = await GetDnsRecordsForCustomers(new[] { customer.Name }, ipv6Only: false);
        return FormatDnsCsv(records);
    }

    // ── B2: DNS CSV all-customers ───────────────────────────────────

    public async Task<string> ExportCsvAll()
    {
        var records = await GetDnsRecordsForCustomers(null, ipv6Only: false);
        return FormatDnsCsv(records);
    }

    // ── B3: DNS NAT format ──────────────────────────────────────────

    public async Task<string> ExportNat()
    {
        var records = await GetNatRecords();
        return FormatNatCsv(records);
    }

    // ── B4: DNS IPv6 per-customer ───────────────────────────────────

    public async Task<string?> ExportIpv6ForCustomer(int customerId)
    {
        var customer = await _db.Customers.FindAsync(customerId);
        if (customer == null) return null;

        var records = await GetDnsRecordsForCustomers(new[] { customer.Name }, ipv6Only: true);
        return FormatDnsCsv(records);
    }

    public async Task<string> ExportIpv6All()
    {
        var records = await GetDnsRecordsForCustomers(null, ipv6Only: true);
        return FormatDnsCsv(records);
    }

    // ── Core query: build DNS export records from device interfaces ─

    private async Task<List<DnsExportRecord>> GetDnsRecordsForCustomers(
        string[]? customerNames, bool ipv6Only)
    {
        // Query device interfaces that have hostname + IP + domain
        var query = _db.DeviceInterfaces
            .Include(i => i.Hostname).ThenInclude(h => h!.DnsDomain).ThenInclude(d => d!.Customer)
            .Include(i => i.IpAddress)
            .Include(i => i.Customer)
            .Where(i =>
                i.HostnameId != null &&
                i.Hostname!.DnsDomainId != null &&
                i.IpAddressId != null &&
                !i.Hostname.Deleted &&
                !i.IpAddress!.Deleted)
            .AsNoTracking();

        // Filter by DnsExport flag on customer
        if (customerNames != null)
        {
            query = query.Where(i =>
                (i.Customer != null && customerNames.Contains(i.Customer.Name)) ||
                (i.Hostname!.DnsDomain!.Customer != null && customerNames.Contains(i.Hostname.DnsDomain.Customer.Name)));
        }
        else
        {
            // All customers with DnsExport=true
            query = query.Where(i =>
                (i.Customer != null && i.Customer.DnsExport) ||
                (i.Hostname!.DnsDomain!.Customer != null && i.Hostname.DnsDomain.Customer.DnsExport));
        }

        var interfaces = await query.ToListAsync();
        var results = new List<DnsExportRecord>();

        foreach (var iface in interfaces)
        {
            var hostname = iface.Hostname!;
            var domain = hostname.DnsDomain!;
            var ip = iface.IpAddress!;
            // Determine customer name: prefer interface customer, fallback to domain customer
            var custName = iface.Customer?.Name ?? domain.Customer?.Name ?? "Unknown";
            var fqdn = $"{hostname.Name}.{domain.Domain}";

            bool isIpv6 = ip.Ipv6Address != null;

            if (ipv6Only && !isIpv6) continue;
            if (!ipv6Only && isIpv6) continue;

            if (isIpv6)
            {
                var ipv6Addr = ip.Ipv6Address!;

                // AAAA record
                results.Add(new DnsExportRecord
                {
                    Lhs = fqdn,
                    RecType = "aaaa",
                    Rhs = ipv6Addr,
                    CustomerName = custName,
                    SortFqdn = fqdn,
                    SortIp = ipv6Addr.ToUpperInvariant(),
                    SortOrder = 1
                });

                // PTR record (IPv6 reverse)
                var ptrName = GenerateIpv6Ptr(ipv6Addr);
                if (ptrName != null)
                {
                    results.Add(new DnsExportRecord
                    {
                        Lhs = ptrName,
                        RecType = "ptr",
                        Rhs = fqdn,
                        CustomerName = custName,
                        SortFqdn = fqdn,
                        SortIp = ipv6Addr.ToUpperInvariant(),
                        SortOrder = 2
                    });
                }
            }
            else
            {
                var ipv4Addr = ip.Address;

                // A record
                results.Add(new DnsExportRecord
                {
                    Lhs = fqdn,
                    RecType = "a",
                    Rhs = ipv4Addr,
                    CustomerName = custName,
                    SortFqdn = fqdn,
                    SortIp = ip.AddressNorm.ToString("D10"),
                    SortOrder = 1
                });

                // PTR record (IPv4 reverse)
                var ptrName = GenerateIpv4Ptr(ipv4Addr);
                if (ptrName != null)
                {
                    results.Add(new DnsExportRecord
                    {
                        Lhs = ptrName,
                        RecType = "ptr",
                        Rhs = fqdn,
                        CustomerName = custName,
                        SortFqdn = fqdn,
                        SortIp = ip.AddressNorm.ToString("D10"),
                        SortOrder = 2
                    });
                }
            }

            // CNAME records: find hostnames that are aliases (ARecordId points to this hostname)
            if (hostname.Primary)
            {
                var cnames = await _db.Hostnames
                    .Include(h => h.DnsDomain)
                    .Where(h => h.ARecordId == hostname.Id && !h.Deleted && h.DnsDomainId != null)
                    .AsNoTracking()
                    .ToListAsync();

                foreach (var cname in cnames)
                {
                    var cnameFqdn = $"{cname.Name}.{cname.DnsDomain!.Domain}";
                    results.Add(new DnsExportRecord
                    {
                        Lhs = cnameFqdn,
                        RecType = "cname",
                        Rhs = fqdn,
                        CustomerName = custName,
                        SortFqdn = fqdn,
                        SortIp = isIpv6
                            ? ip.Ipv6Address!.ToUpperInvariant()
                            : ip.AddressNorm.ToString("D10"),
                        SortOrder = 3
                    });
                }
            }
        }

        // Sort matching original: sortorder2 (fqdn), ipaIPAddressNorm, sortorder
        return results
            .OrderBy(r => r.SortFqdn, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.SortIp)
            .ThenBy(r => r.SortOrder)
            .ToList();
    }

    // ── NAT records query ───────────────────────────────────────────

    private async Task<List<DnsNatRecord>> GetNatRecords()
    {
        // NAT records: IP addresses that have a ParentId (NAT mapping)
        // and a NatHostname linking to a hostname+domain
        // In DDI model: IpAddress.ParentId > 0 means NAT

        // Get all device interfaces with their full chain
        var interfaces = await _db.DeviceInterfaces
            .Include(i => i.Device)
            .Include(i => i.Hostname).ThenInclude(h => h!.DnsDomain)
            .Include(i => i.IpAddress).ThenInclude(a => a!.IpRange)
                .ThenInclude(r => r!.IpBand).ThenInclude(b => b!.Network)
                .ThenInclude(n => n!.RoutingDomain)
            .Include(i => i.Customer)
            .Where(i =>
                i.HostnameId != null &&
                i.Hostname!.DnsDomainId != null &&
                i.IpAddressId != null &&
                !i.Hostname.Deleted &&
                !i.IpAddress!.Deleted)
            .AsNoTracking()
            .ToListAsync();

        var results = new List<DnsNatRecord>();

        foreach (var iface in interfaces)
        {
            var hostname = iface.Hostname!;
            var domain = hostname.DnsDomain!;
            var ip = iface.IpAddress!;
            var ipAddress = ip.Address;
            var fqdn = $"{hostname.Name}.{domain.Domain}";

            // Get routing domain name through the chain
            var rdName = ip.IpRange?.IpBand?.Network?.RoutingDomain?.Name ?? "";

            // Get email from device (if available - simplified since we don't have Person model yet)
            var email = "unknown";

            // A record
            results.Add(new DnsNatRecord
            {
                RecType = "A",
                Hostname = hostname.Name,
                Domain = domain.Domain,
                Value = ipAddress,
                Zone = rdName,
                Email = email,
                IsPrimary = true
            });

            // PTR record
            var ptrLast = ipAddress.Split('.').LastOrDefault() ?? "";
            var ptrDomain = GenerateIpv4Ptr(ipAddress);
            if (ptrDomain != null)
            {
                // Extract just the domain part (without the first octet)
                var parts = ipAddress.Split('.');
                if (parts.Length == 4)
                {
                    var reverseDomain = $"{parts[1]}.{parts[2]}.{parts[3]}.in-addr.arpa";
                    results.Add(new DnsNatRecord
                    {
                        RecType = "PTR",
                        Hostname = parts[0], // first octet reversed = last octet
                        Domain = reverseDomain,
                        Value = fqdn,
                        Zone = rdName,
                        Email = email,
                        IsPrimary = false
                    });
                }
            }
        }

        return results;
    }

    // ── Formatting ──────────────────────────────────────────────────

    /// <summary>
    /// Format DNS CSV matching original: DNSRecord header + lhs;[ttl];;rectype;;rhs;;CustomerName
    /// </summary>
    private static string FormatDnsCsv(List<DnsExportRecord> records)
    {
        var sb = new StringBuilder();
        sb.AppendLine("DNSRecord");
        foreach (var rec in records)
        {
            // Format: lhs;[ttl];;rectype;;rhs;;CustomerName
            // TTL is typically empty (null) in the original export
            sb.AppendLine($"{rec.Lhs};;;{rec.RecType};;{rec.Rhs};;{rec.CustomerName}");
        }
        return sb.ToString();
    }

    /// <summary>
    /// Format NAT CSV matching original: results header + RecType;;;Hostname;Domain;;Value;;Zone;;Email;;;;
    /// </summary>
    private static string FormatNatCsv(List<DnsNatRecord> records)
    {
        var sb = new StringBuilder();
        sb.AppendLine("results");
        foreach (var rec in records)
        {
            sb.AppendLine($"{rec.RecType};;;{rec.Hostname};{rec.Domain};;{rec.Value};;{rec.Zone};;{rec.Email};;;;");
        }
        return sb.ToString();
    }

    // ── IPv4/IPv6 reverse helpers ───────────────────────────────────

    private static string? GenerateIpv4Ptr(string ipAddress)
    {
        var parts = ipAddress.Split('.');
        if (parts.Length != 4) return null;
        return $"{parts[3]}.{parts[2]}.{parts[1]}.{parts[0]}.in-addr.arpa";
    }

    /// <summary>
    /// Generate IPv6 PTR name: expand to full 32 hex chars, reverse each nibble, join with dots + .ip6.arpa
    /// </summary>
    private static string? GenerateIpv6Ptr(string ipv6Address)
    {
        if (!IPAddress.TryParse(ipv6Address, out var ip)) return null;
        if (ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetworkV6) return null;

        var bytes = ip.GetAddressBytes();
        var nibbles = new char[32];
        for (int i = 0; i < 16; i++)
        {
            nibbles[i * 2] = GetHexChar((bytes[i] >> 4) & 0x0F);
            nibbles[i * 2 + 1] = GetHexChar(bytes[i] & 0x0F);
        }

        // Reverse and join with dots
        var reversed = nibbles.Reverse().Select(c => c.ToString());
        return string.Join(".", reversed) + ".ip6.arpa";
    }

    private static char GetHexChar(int nibble) => "0123456789abcdef"[nibble];

    // ── Helper: get customers with DnsExport flag ───────────────────

    public async Task<List<DnsExportCustomerInfo>> GetExportableCustomers()
    {
        return await _db.Customers
            .Where(c => c.DnsExport)
            .Select(c => new DnsExportCustomerInfo { Id = c.Id, Name = c.Name })
            .OrderBy(c => c.Name)
            .ToListAsync();
    }
}

// ── DTOs ────────────────────────────────────────────────────────────

public class DnsExportRecord
{
    public string Lhs { get; set; } = string.Empty;
    public string RecType { get; set; } = string.Empty;
    public string Rhs { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string SortFqdn { get; set; } = string.Empty;
    public string SortIp { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public class DnsNatRecord
{
    public string RecType { get; set; } = string.Empty;
    public string Hostname { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}

public class DnsExportCustomerInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
