using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Services;

public class DeviceService
{
    private readonly AppDbContext _db;

    public DeviceService(AppDbContext db) => _db = db;

    // ── MAC Address Validation ─────────────────────────────────────

    /// <summary>Validate and normalize MAC address to XX:XX:XX:XX:XX:XX format</summary>
    public (bool IsValid, string? Normalized, string? Error) ValidateMac(string mac)
    {
        if (string.IsNullOrWhiteSpace(mac))
            return (false, null, "MAC address is required");

        // Remove common separators and whitespace
        var cleaned = mac.Trim().ToUpperInvariant()
            .Replace(":", "").Replace("-", "").Replace(".", "");

        if (cleaned.Length != 12 || !Regex.IsMatch(cleaned, "^[0-9A-F]{12}$"))
            return (false, null, "Invalid MAC address format. Use XX:XX:XX:XX:XX:XX");

        // Normalize to XX:XX:XX:XX:XX:XX
        var normalized = string.Join(":",
            Enumerable.Range(0, 6).Select(i => cleaned.Substring(i * 2, 2)));

        return (true, normalized, null);
    }

    /// <summary>Check if MAC address is already registered (excluding given id)</summary>
    public async Task<bool> IsMacDuplicate(string normalizedMac, int? excludeId = null)
    {
        var query = _db.MacAddresses.Where(m => m.Address == normalizedMac);
        if (excludeId.HasValue)
            query = query.Where(m => m.Id != excludeId.Value);
        return await query.AnyAsync();
    }

    // ── Hostname Validation ────────────────────────────────────────

    public (bool IsValid, string? Error) ValidateHostname(string hostname)
    {
        if (string.IsNullOrWhiteSpace(hostname))
            return (false, "Hostname is required");

        hostname = hostname.Trim();
        if (hostname.Length > 63)
            return (false, "Hostname must be 63 characters or less");

        if (!Regex.IsMatch(hostname, @"^[a-zA-Z0-9]([a-zA-Z0-9-]*[a-zA-Z0-9])?$"))
            return (false, "Hostname must contain only alphanumeric characters and hyphens, and cannot start or end with a hyphen");

        return (true, null);
    }

    /// <summary>Check if hostname+domain combo is unique (excluding given id)</summary>
    public async Task<bool> IsHostnameDuplicate(string name, int? dnsDomainId, int? excludeId = null)
    {
        var query = _db.Hostnames
            .Where(h => h.Name == name && h.DnsDomainId == dnsDomainId);
        if (excludeId.HasValue)
            query = query.Where(h => h.Id != excludeId.Value);
        return await query.AnyAsync();
    }

    // ── Interface with auto-allocation ─────────────────────────────

    /// <summary>Add interface to device with auto-registration of IP, creation of DNS A record</summary>
    public async Task<(DeviceInterface? Interface, string? Error)> AddInterface(
        int deviceId, string? macAddress, int? ipAddressId, string? hostname,
        int? dnsDomainId, int? zoneId, int? customerId)
    {
        var device = await _db.Devices.FindAsync(deviceId);
        if (device == null)
            return (null, "Device not found");

        var iface = new DeviceInterface
        {
            DeviceId = deviceId,
            ZoneId = zoneId,
            CustomerId = customerId,
            Timestamp = DateTime.UtcNow,
        };

        // Handle MAC address
        if (!string.IsNullOrWhiteSpace(macAddress))
        {
            var (isValid, normalized, error) = ValidateMac(macAddress);
            if (!isValid) return (null, error);

            // Find existing or create new
            var existingMac = await _db.MacAddresses
                .FirstOrDefaultAsync(m => m.Address == normalized);
            if (existingMac != null)
            {
                iface.MacAddressId = existingMac.Id;
            }
            else
            {
                var mac = new MacAddress
                {
                    Address = normalized!,
                    CustomerId = customerId,
                };
                _db.MacAddresses.Add(mac);
                await _db.SaveChangesAsync();
                iface.MacAddressId = mac.Id;
            }
        }

        // Handle IP address - register it
        if (ipAddressId.HasValue)
        {
            var ip = await _db.IpAddresses.FindAsync(ipAddressId.Value);
            if (ip == null) return (null, "IP address not found");

            if (ip.Registered)
                return (null, $"IP address {ip.Address} is already registered");

            ip.Registered = true;
            ip.Timestamp = DateTime.UtcNow;
            iface.IpAddressId = ipAddressId;
        }

        // Handle Hostname
        if (!string.IsNullOrWhiteSpace(hostname))
        {
            var (hValid, hError) = ValidateHostname(hostname);
            if (!hValid) return (null, hError);

            if (await IsHostnameDuplicate(hostname, dnsDomainId))
                return (null, $"Hostname '{hostname}' already exists in this domain");

            var hn = new Hostname
            {
                Name = hostname,
                DnsDomainId = dnsDomainId,
                Primary = true,
            };
            _db.Hostnames.Add(hn);
            await _db.SaveChangesAsync();
            iface.HostnameId = hn.Id;

            // Auto-create DNS A record if we have IP and domain
            if (ipAddressId.HasValue && dnsDomainId.HasValue)
            {
                var ip = await _db.IpAddresses.FindAsync(ipAddressId.Value);
                if (ip != null)
                {
                    // Find the A record type (Id=1 from seed)
                    var aRecordType = await _db.DnsRecordTypes
                        .FirstOrDefaultAsync(t => t.Name == "A");
                    if (aRecordType != null)
                    {
                        var dnsRecord = new DnsRecord
                        {
                            Name = hostname,
                            Value = ip.Address,
                            DnsDomainId = dnsDomainId.Value,
                            RecordTypeId = aRecordType.Id,
                            Ttl = 3600,
                            Timestamp = DateTime.UtcNow,
                        };
                        _db.DnsRecords.Add(dnsRecord);
                        hn.ARecordId = dnsRecord.Id;
                    }
                }
            }
        }

        _db.DeviceInterfaces.Add(iface);
        await _db.SaveChangesAsync();

        // Reload with includes
        var result = await _db.DeviceInterfaces
            .Include(i => i.MacAddress)
            .Include(i => i.IpAddress)
            .Include(i => i.Hostname).ThenInclude(h => h!.DnsDomain)
            .Include(i => i.Zone)
            .FirstAsync(i => i.Id == iface.Id);

        return (result, null);
    }

    // ── Global Search ──────────────────────────────────────────────

    public async Task<GlobalSearchResult> GlobalSearch(string query)
    {
        var result = new GlobalSearchResult();
        if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
            return result;

        var q = query.Trim();

        // Search devices
        result.Devices = await _db.Devices
            .Include(d => d.Type)
            .Include(d => d.Node)
            .Where(d => d.Label.Contains(q) ||
                (d.SerialNo != null && d.SerialNo.Contains(q)))
            .Take(30)
            .ToListAsync();

        // Search IP addresses
        result.IpAddresses = await _db.IpAddresses
            .Include(a => a.IpRange).ThenInclude(r => r.IpBand)
            .Where(a => a.Address.Contains(q))
            .Take(30)
            .ToListAsync();

        // Search MAC addresses
        result.MacAddresses = await _db.MacAddresses
            .Where(m => m.Address.Contains(q.ToUpperInvariant().Replace("-", ":").Replace(".", ":")))
            .Take(30)
            .ToListAsync();

        // Search hostnames
        result.Hostnames = await _db.Hostnames
            .Include(h => h.DnsDomain)
            .Where(h => h.Name.Contains(q))
            .Take(30)
            .ToListAsync();

        // Search DNS records
        result.DnsRecords = await _db.DnsRecords
            .Include(r => r.RecordType)
            .Include(r => r.DnsDomain)
            .Where(r => r.Name.Contains(q) || r.Value.Contains(q))
            .Take(30)
            .ToListAsync();

        return result;
    }

    // ── Dashboard Stats ────────────────────────────────────────────

    public async Task<DashboardStats> GetDashboardStats()
    {
        return new DashboardStats
        {
            TotalDevices = await _db.Devices.CountAsync(),
            TotalInterfaces = await _db.DeviceInterfaces.CountAsync(),
            TotalIpAddresses = await _db.IpAddresses.CountAsync(),
            RegisteredIpAddresses = await _db.IpAddresses.CountAsync(a => a.Registered),
            FreeIpAddresses = await _db.IpAddresses.CountAsync(a => !a.Registered),
            TotalDnsDomains = await _db.DnsDomains.CountAsync(),
            TotalDnsRecords = await _db.DnsRecords.CountAsync(),
            TotalDhcpServers = await _db.DhcpServers.CountAsync(),
            TotalMacAddresses = await _db.MacAddresses.CountAsync(),
            TotalHostnames = await _db.Hostnames.CountAsync(),
        };
    }
}

// ── DTOs ───────────────────────────────────────────────────────────

public class GlobalSearchResult
{
    public List<Device> Devices { get; set; } = [];
    public List<IpAddress> IpAddresses { get; set; } = [];
    public List<MacAddress> MacAddresses { get; set; } = [];
    public List<Hostname> Hostnames { get; set; } = [];
    public List<DnsRecord> DnsRecords { get; set; } = [];
}

public class DashboardStats
{
    public int TotalDevices { get; set; }
    public int TotalInterfaces { get; set; }
    public int TotalIpAddresses { get; set; }
    public int RegisteredIpAddresses { get; set; }
    public int FreeIpAddresses { get; set; }
    public int TotalDnsDomains { get; set; }
    public int TotalDnsRecords { get; set; }
    public int TotalDhcpServers { get; set; }
    public int TotalMacAddresses { get; set; }
    public int TotalHostnames { get; set; }
}

public class AddInterfaceRequest
{
    public string? MacAddress { get; set; }
    public int? IpAddressId { get; set; }
    public string? Hostname { get; set; }
    public int? DnsDomainId { get; set; }
    public int? ZoneId { get; set; }
    public int? CustomerId { get; set; }
}
