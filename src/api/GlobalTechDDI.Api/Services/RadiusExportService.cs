using System.Text;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;

namespace GlobalTechDDI.Api.Services;

/// <summary>
/// RADIUS export service — generates RadiusExport_FQDN.txt and RadiusExport_MAC.txt
/// matching the original GlobalTech format.
/// FQDN: MAC-dash.FQDN;DeviceType;Country;Location;Email;AuthType;VLAN:Customer;...;
/// MAC:  MAC-dash;DeviceType;Country;Location;Email;AuthType;VLAN:Customer;...;
/// </summary>
public class RadiusExportService
{
    private readonly AppDbContext _db;

    public RadiusExportService(AppDbContext db) => _db = db;

    // ── C2: RADIUS FQDN export ──────────────────────────────────────

    public async Task<string> ExportFqdn()
    {
        var rows = await GetRadiusData();
        return FormatFqdn(rows);
    }

    // ── C3: RADIUS MAC export ───────────────────────────────────────

    public async Task<string> ExportMac()
    {
        var rows = await GetRadiusData();
        return FormatMac(rows);
    }

    // ── Helper: list customers with RadiusExport flag ───────────────

    public async Task<List<RadiusExportCustomerInfo>> GetExportableCustomers()
    {
        return await _db.Customers
            .Where(c => c.RadiusExport)
            .Select(c => new RadiusExportCustomerInfo { Id = c.Id, Name = c.Name })
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    // ── Core query ──────────────────────────────────────────────────

    private async Task<List<RadiusDeviceRow>> GetRadiusData()
    {
        // Load all device interfaces that have a zone assigned and belong to
        // a customer with RadiusExport=true.  Include the full chain needed
        // for RADIUS output: MAC, Hostname+Domain, Device+Type+Node, Zone+Customer.
        var interfaces = await _db.DeviceInterfaces
            .Include(i => i.MacAddress)
            .Include(i => i.Hostname).ThenInclude(h => h!.DnsDomain)
            .Include(i => i.Device).ThenInclude(d => d.Type)
            .Include(i => i.Device).ThenInclude(d => d.Node)
            .Include(i => i.Zone).ThenInclude(z => z!.Customer)
            .Include(i => i.Customer)
            .Where(i =>
                i.ZoneId != null &&
                i.Zone!.CustomerId != null &&
                i.Zone.Customer!.RadiusExport &&
                // Must have at least MAC or hostname
                (i.MacAddressId != null || i.HostnameId != null))
            .AsNoTracking()
            .ToListAsync();

        // Exclude guest WLAN zone (matching original: zonName != 'WL-SWSGUEST')
        interfaces = interfaces
            .Where(i => !string.Equals(i.Zone?.Name, "WL-SWSGUEST", StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Group interfaces by device to collect all VLANs per device
        var byDevice = interfaces.GroupBy(i => i.DeviceId);

        var result = new List<RadiusDeviceRow>();

        foreach (var group in byDevice)
        {
            var first = group.First();
            var device = first.Device;

            // Determine MAC address (prefer first interface that has one)
            var macIface = group.FirstOrDefault(i => i.MacAddress != null);
            var macAddress = macIface?.MacAddress?.Address;

            // Determine FQDN (prefer first interface that has hostname+domain)
            var fqdnIface = group.FirstOrDefault(i =>
                i.Hostname != null &&
                i.Hostname.DnsDomain != null &&
                !i.Hostname.DnsDomain.Domain.StartsWith("NO/DNS", StringComparison.OrdinalIgnoreCase));
            string? fqdn = null;
            if (fqdnIface?.Hostname?.DnsDomain != null)
                fqdn = $"{fqdnIface.Hostname.Name}.{fqdnIface.Hostname.DnsDomain.Domain}";

            // Skip device if it has neither MAC nor FQDN
            if (macAddress == null && fqdn == null) continue;

            // Map device type to RADIUS export format
            var deviceType = MapDeviceType(device.Type?.Name);

            // Country & location from device's Node
            var countryCode = device.Node?.CountryCode ?? "";
            var location = device.Node?.Name ?? "";

            // Contact email from device
            var email = device.ContactEmail ?? "";

            // Auth type: fallback to "M" (MAC auth) if not set
            var authType = device.AuthType ?? "M";

            // Collect VLANs: zone names starting with VL- or WL-, with customer name
            // Sort by ZoneMaster descending (master VLAN first), then by zone name
            var vlans = group
                .Where(i => i.Zone != null && IsVlanZone(i.Zone.Name))
                .OrderByDescending(i => i.ZoneMaster)
                .ThenBy(i => i.Zone!.Name)
                .Select(i => new RadiusVlan
                {
                    VlanName = i.Zone!.Name,
                    CustomerName = i.Zone.Customer?.Name ?? i.Customer?.Name ?? "",
                    IsMaster = i.ZoneMaster
                })
                .DistinctBy(v => v.VlanName)
                .Take(3) // cutoff_vlan default = 3 from original
                .ToList();

            // If device has no VL-/WL- zones, include the first zone anyway
            // (matching original: fallback when no vl-/wl- zone exists)
            if (!vlans.Any())
            {
                var fallback = group.FirstOrDefault(i => i.Zone != null);
                if (fallback?.Zone != null)
                {
                    vlans.Add(new RadiusVlan
                    {
                        VlanName = "",
                        CustomerName = fallback.Zone.Customer?.Name ?? fallback.Customer?.Name ?? "",
                        IsMaster = fallback.ZoneMaster
                    });
                }
            }

            result.Add(new RadiusDeviceRow
            {
                MacAddress = macAddress != null ? FormatMacDash(macAddress) : null,
                Fqdn = fqdn,
                DeviceType = deviceType,
                CountryCode = countryCode,
                Location = location,
                Email = email,
                AuthType = authType,
                Vlans = vlans
            });
        }

        return result;
    }

    // ── Formatting ──────────────────────────────────────────────────

    private static string FormatFqdn(List<RadiusDeviceRow> rows)
    {
        var sb = new StringBuilder();

        // Only include rows that have both MAC and FQDN
        foreach (var row in rows.Where(r => r.MacAddress != null && r.Fqdn != null)
            .OrderBy(r => r.Fqdn, StringComparer.OrdinalIgnoreCase))
        {
            // Format: MAC-dash.FQDN;DeviceType;Country;Location;Email;AuthType;VLAN:Customer;VLAN2:Customer;
            sb.Append(row.MacAddress).Append('.').Append(row.Fqdn).Append(';');
            sb.Append(row.DeviceType).Append(';');
            sb.Append(row.CountryCode).Append(';');
            sb.Append(row.Location).Append(';');
            sb.Append(row.Email).Append(';');
            sb.Append(row.AuthType).Append(';');
            AppendVlans(sb, row.Vlans);
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string FormatMac(List<RadiusDeviceRow> rows)
    {
        var sb = new StringBuilder();

        // Only include rows that have MAC
        foreach (var row in rows.Where(r => r.MacAddress != null)
            .OrderBy(r => r.MacAddress, StringComparer.OrdinalIgnoreCase))
        {
            // Format: MAC-dash;DeviceType;Country;Location;Email;AuthType;VLAN:Customer;VLAN2:Customer;
            sb.Append(row.MacAddress).Append(';');
            sb.Append(row.DeviceType).Append(';');
            sb.Append(row.CountryCode).Append(';');
            sb.Append(row.Location).Append(';');
            sb.Append(row.Email).Append(';');
            sb.Append(row.AuthType).Append(';');
            AppendVlans(sb, row.Vlans);
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static void AppendVlans(StringBuilder sb, List<RadiusVlan> vlans)
    {
        foreach (var vlan in vlans)
        {
            sb.Append(vlan.VlanName);
            if (!string.IsNullOrEmpty(vlan.CustomerName))
                sb.Append(':').Append(vlan.CustomerName);
            sb.Append(';');
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────

    /// <summary>
    /// Map DDI device type names to original RADIUS export format.
    /// Original mapping: printer/multiple → Printer, phone → Telefon, WLAN AP Bridged → wlanbr, else → OTHER
    /// </summary>
    private static string MapDeviceType(string? typeName)
    {
        if (string.IsNullOrEmpty(typeName)) return "OTHER";
        var lower = typeName.ToLowerInvariant();
        if (lower.Contains("printer")) return "Printer";
        if (lower.Contains("phone") || lower.Contains("telefon")) return "Telefon";
        if (lower.Contains("wlan")) return "wlanbr";
        return "OTHER";
    }

    /// <summary>
    /// Check if zone name is a VLAN zone (starts with VL- or WL-).
    /// </summary>
    private static bool IsVlanZone(string zoneName)
    {
        return zoneName.StartsWith("VL-", StringComparison.OrdinalIgnoreCase) ||
               zoneName.StartsWith("WL-", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Format MAC address as dash-separated (00-01-E3-22-38-88).
    /// Input may be colon-separated, dash-separated, or plain hex.
    /// </summary>
    private static string FormatMacDash(string mac)
    {
        // Remove all separators and normalize
        var hex = mac.Replace(":", "").Replace("-", "").Replace(".", "").ToUpperInvariant();
        if (hex.Length != 12) return mac; // can't normalize, return as-is

        return $"{hex[0..2]}-{hex[2..4]}-{hex[4..6]}-{hex[6..8]}-{hex[8..10]}-{hex[10..12]}";
    }
}

// ── DTOs ────────────────────────────────────────────────────────────

public class RadiusDeviceRow
{
    public string? MacAddress { get; set; }
    public string? Fqdn { get; set; }
    public string DeviceType { get; set; } = "OTHER";
    public string CountryCode { get; set; } = "";
    public string Location { get; set; } = "";
    public string Email { get; set; } = "";
    public string AuthType { get; set; } = "M";
    public List<RadiusVlan> Vlans { get; set; } = [];
}

public class RadiusVlan
{
    public string VlanName { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public bool IsMaster { get; set; }
}

public class RadiusExportCustomerInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
