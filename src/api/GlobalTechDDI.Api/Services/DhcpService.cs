using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Services;

public class DhcpService
{
    private readonly AppDbContext _db;

    public DhcpService(AppDbContext db) => _db = db;

    /// <summary>
    /// Get DHCP tree: Server → SharedNetwork → Subnet (IpBand) → Scope (IpRange)
    /// </summary>
    public async Task<object> GetTreeAsync()
    {
        var servers = await _db.DhcpServers
            .Include(s => s.Node)
            .Include(s => s.Customer)
            .OrderBy(s => s.Name)
            .ToListAsync();

        var failovers = await _db.DhcpFailovers
            .Include(f => f.PrimaryServer)
            .Include(f => f.SecondaryServer)
            .ToListAsync();

        var sharedNetworks = await _db.SharedNetworks
            .Include(s => s.Failover)
            .ToListAsync();

        var ipBands = await _db.IpBands
            .IgnoreQueryFilters()
            .Where(b => !b.Deleted && (b.DhcpMainServerId != null || b.SharedNetworkId != null))
            .Include(b => b.Network)
            .Include(b => b.IpRanges.Where(r => !r.Deleted))
            .Include(b => b.SharedNetwork)
            .Include(b => b.Failover)
            .ToListAsync();

        return servers.Select(server => new
        {
            server.Id,
            server.Name,
            server.IpAddress,
            server.Description,
            NodeName = server.Node?.Name,
            CustomerName = server.Customer?.Name,
            Failovers = failovers
                .Where(f => f.PrimaryServerId == server.Id || f.SecondaryServerId == server.Id)
                .Select(f => new
                {
                    f.Id,
                    f.Name,
                    PrimaryServerName = f.PrimaryServer?.Name,
                    SecondaryServerName = f.SecondaryServer?.Name,
                }),
            SharedNetworks = sharedNetworks
                .Where(sn => ipBands.Any(b => b.SharedNetworkId == sn.Id && b.DhcpMainServerId == server.Id))
                .Select(sn => new
                {
                    sn.Id,
                    sn.Name,
                    sn.Description,
                    FailoverName = sn.Failover?.Name,
                    Subnets = ipBands
                        .Where(b => b.SharedNetworkId == sn.Id && b.DhcpMainServerId == server.Id)
                        .Select(MapIpBandToSubnet)
                }),
            StandaloneSubnets = ipBands
                .Where(b => b.SharedNetworkId == null && b.DhcpMainServerId == server.Id)
                .Select(MapIpBandToSubnet)
        });
    }

    private static object MapIpBandToSubnet(IpBand b) => new
    {
        b.Id,
        Subnet = $"{b.IpAddress}/{b.Cidr}",
        b.Gateway,
        b.Broadcast,
        b.DhcpLeaseTime,
        b.DhcpPriDns,
        b.DhcpSecDns,
        b.DhcpDnsSuffix,
        NetworkName = b.Network?.Name,
        Scopes = b.IpRanges.Select(r => new
        {
            r.Id,
            r.Begin,
            r.End,
            r.IpCount,
            r.IpCountFree,
            r.Dynamic,
            r.DhcpLeaseTime,
            TypeName = r.Type?.Name
        })
    };

    /// <summary>
    /// Get scopes (IpBands) assigned to a DHCP server
    /// </summary>
    public async Task<List<object>> GetScopesAsync(int serverId)
    {
        var bands = await _db.IpBands
            .IgnoreQueryFilters()
            .Where(b => !b.Deleted && (b.DhcpMainServerId == serverId || b.DhcpBackupServerId == serverId))
            .Include(b => b.Network)
            .Include(b => b.IpRanges.Where(r => !r.Deleted))
            .Include(b => b.SharedNetwork)
            .Include(b => b.Failover)
            .OrderBy(b => b.IpAddress)
            .ToListAsync();

        return bands.Select(b => (object)new
        {
            b.Id,
            Subnet = $"{b.IpAddress}/{b.Cidr}",
            b.Gateway,
            b.Broadcast,
            b.DhcpLeaseTime,
            b.DhcpRenewal,
            b.DhcpRebinding,
            b.DhcpPriDns,
            b.DhcpSecDns,
            b.DhcpDnsSuffix,
            b.SharedNetworkId,
            SharedNetworkName = b.SharedNetwork?.Name,
            b.FailoverId,
            FailoverName = b.Failover?.Name,
            NetworkName = b.Network?.Name,
            IsMain = b.DhcpMainServerId == serverId,
            Ranges = b.IpRanges.Select(r => new
            {
                r.Id,
                r.Begin,
                r.End,
                r.IpCount,
                r.IpCountFree,
                r.Dynamic,
                r.DhcpLeaseTime
            })
        }).ToList();
    }

    /// <summary>
    /// Generate ISC dhcpd.conf for a DHCP server (matching original GlobalTech format)
    /// </summary>
    public async Task<string> GenerateConfigAsync(int serverId)
    {
        var server = await _db.DhcpServers
            .Include(s => s.Export).ThenInclude(e => e!.DdnsKey)
            .Include(s => s.Export).ThenInclude(e => e!.ParameterSets).ThenInclude(ep => ep.ParameterSet)
                .ThenInclude(ps => ps.Params).ThenInclude(p => p.Parameter)
            .Include(s => s.Export).ThenInclude(e => e!.ParameterSets).ThenInclude(ep => ep.ParameterSet)
                .ThenInclude(ps => ps.Options).ThenInclude(o => o.Option)
            .Include(s => s.ParameterSets).ThenInclude(sp => sp.ParameterSet)
                .ThenInclude(ps => ps.Params).ThenInclude(p => p.Parameter)
            .Include(s => s.ParameterSets).ThenInclude(sp => sp.ParameterSet)
                .ThenInclude(ps => ps.Options).ThenInclude(o => o.Option)
            .FirstOrDefaultAsync(s => s.Id == serverId);

        if (server == null) return "# Server not found";

        var export = server.Export;
        var sb = new StringBuilder();

        // ── Description section ──────────────────────────────────────
        sb.AppendLine("### Start description section");
        sb.AppendLine("# DHCP Config generated for");
        sb.AppendLine("# Database: production");
        sb.AppendLine($"# Export  : {export?.Name ?? "default"}");
        sb.AppendLine($"# Server  : {server.Name}");
        sb.AppendLine($"# Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine();

        // ── Option-definitions section ───────────────────────────────
        sb.AppendLine("### start option-definitions-layer");

        var customOptions = await _db.DhcpOptions
            .Where(o => o.IsUserDefined)
            .Include(o => o.SubOptions)
            .OrderBy(o => o.Code)
            .ToListAsync();

        foreach (var opt in customOptions)
        {
            if (!string.IsNullOrEmpty(opt.Description))
                sb.AppendLine($"# {opt.Description}");

            if (opt.SubOptions.Any())
            {
                // Encapsulated option space
                sb.AppendLine($"option space {opt.Name};");
                foreach (var sub in opt.SubOptions.OrderBy(s => s.Number))
                {
                    sb.AppendLine($"option {opt.Name}.{sub.Number} code {sub.Number} = {sub.Type ?? "text"};");
                }
                sb.AppendLine($"option {opt.Name}-encap code {opt.Code} = encapsulate {opt.Name};");
            }
            else
            {
                sb.AppendLine($"option {opt.Name} code {opt.Code} = {opt.Type ?? "text"};");
            }
        }
        sb.AppendLine();

        // ── Export-layer (global parameters & options) ────────────────
        sb.AppendLine("### end option-definitions-layer, start export-layer");

        // DDNS configuration from export
        if (export != null)
        {
            if (export.DdnsUpdates)
            {
                sb.AppendLine("ddns-updates on;");
                sb.AppendLine("ddns-update-style interim;");
                if (export.DoForwardUpdates)
                    sb.AppendLine("do-forward-updates;");
                if (export.DoReverseUpdates)
                    sb.AppendLine("update-static-leases on;");
                if (export.DdnsKey != null)
                {
                    sb.AppendLine();
                    sb.AppendLine($"key {export.DdnsKey.Name} {{");
                    sb.AppendLine($"  algorithm {export.DdnsKey.Algorithm};");
                    sb.AppendLine($"  secret \"{export.DdnsKey.Secret}\";");
                    sb.AppendLine("};");
                }
                sb.AppendLine();
            }
            else
            {
                sb.AppendLine("ddns-updates off;");
            }

            // Export-level parameter sets
            foreach (var eps in export.ParameterSets)
            {
                foreach (var param in eps.ParameterSet.Params)
                {
                    var val = param.Value ?? param.Parameter.Value;
                    if (val != null)
                        sb.AppendLine($"{param.Parameter.Name} {val};");
                }
                foreach (var opt in eps.ParameterSet.Options)
                {
                    if (opt.Value != null)
                        sb.AppendLine($"option {opt.Option.Name} {opt.Value};");
                }
            }
        }

        // Server-level parameters & options
        foreach (var sps in server.ParameterSets)
        {
            var ps = sps.ParameterSet;
            if (!ps.IsOptionSet)
            {
                foreach (var param in ps.Params)
                {
                    var val = param.Value ?? param.Parameter.Value;
                    if (val != null)
                        sb.AppendLine($"{param.Parameter.Name} {val};");
                }
            }
            else
            {
                foreach (var opt in ps.Options)
                {
                    if (opt.Value != null)
                        sb.AppendLine($"option {opt.Option.Name} {opt.Value};");
                }
            }
        }
        sb.AppendLine();

        // ── Failover section ─────────────────────────────────────────
        sb.AppendLine("### end export-layer, start failover-layer");

        var failovers = await _db.DhcpFailovers
            .Include(f => f.PrimaryServer)
            .Include(f => f.SecondaryServer)
            .Include(f => f.ParameterSets).ThenInclude(fp => fp.ParameterSet)
                .ThenInclude(ps => ps.Params).ThenInclude(p => p.Parameter)
            .Where(f => f.PrimaryServerId == serverId || f.SecondaryServerId == serverId)
            .ToListAsync();

        foreach (var fo in failovers)
        {
            var isPrimary = fo.PrimaryServerId == serverId;
            var role = isPrimary ? "primary" : "secondary";
            var peerAddress = isPrimary ? fo.SecondaryServer?.IpAddress : fo.PrimaryServer?.IpAddress;

            sb.AppendLine($"failover peer \"{fo.Name}\" {{");
            sb.AppendLine($"  {role};");
            sb.AppendLine($"  address {server.IpAddress};");
            sb.AppendLine($"  peer address {peerAddress};");
            sb.AppendLine($"  port {fo.Port};");
            sb.AppendLine($"  peer port {fo.PeerPort};");
            sb.AppendLine($"  max-response-delay {fo.MaxResponseDelay};");
            sb.AppendLine($"  max-unacked-updates {fo.MaxUnackedUpdates};");

            if (isPrimary)
            {
                sb.AppendLine($"  mclt {fo.McltSeconds};");
                sb.AppendLine($"  split {fo.SplitRatio};");
            }

            sb.AppendLine($"  load balance max seconds {fo.LoadBalanceMaxSeconds};");

            if (fo.AutoPartnerDown.HasValue)
                sb.AppendLine($"  auto-partner-down {fo.AutoPartnerDown};");

            foreach (var fps in fo.ParameterSets)
            {
                foreach (var param in fps.ParameterSet.Params)
                {
                    var val = param.Value ?? param.Parameter.Value;
                    if (val != null)
                        sb.AppendLine($"  {param.Parameter.Name} {val};");
                }
            }

            sb.AppendLine("}");
            sb.AppendLine();
        }

        sb.AppendLine("### end failover-layer");
        sb.AppendLine();

        // ── Declaration section (subnets + hosts) ────────────────────
        sb.AppendLine("### End parameter, start declaration section");

        var sharedNetworks = await _db.SharedNetworks
            .Where(sn => _db.IpBands
                .IgnoreQueryFilters()
                .Any(b => !b.Deleted && b.SharedNetworkId == sn.Id && b.DhcpMainServerId == serverId))
            .Include(sn => sn.Failover)
            .ToListAsync();

        var ipBands = await _db.IpBands
            .IgnoreQueryFilters()
            .Where(b => !b.Deleted && b.DhcpMainServerId == serverId)
            .Include(b => b.IpRanges.Where(r => !r.Deleted))
            .Include(b => b.DhcpParameterSets).ThenInclude(bp => bp.ParameterSet)
                .ThenInclude(ps => ps.Params).ThenInclude(p => p.Parameter)
            .Include(b => b.DhcpParameterSets).ThenInclude(bp => bp.ParameterSet)
                .ThenInclude(ps => ps.Options).ThenInclude(o => o.Option)
            .Include(b => b.DdnsKey)
            .OrderBy(b => b.IpAddress)
            .ToListAsync();

        // Shared networks
        foreach (var sn in sharedNetworks)
        {
            sb.AppendLine($"shared-network \"{sn.Name}\" {{");

            var snBands = ipBands.Where(b => b.SharedNetworkId == sn.Id).ToList();
            foreach (var band in snBands)
            {
                WriteSubnet(sb, band, failovers, "  ");
            }

            sb.AppendLine("}");
            sb.AppendLine();
        }

        // Standalone subnets
        var standaloneBands = ipBands.Where(b => b.SharedNetworkId == null).ToList();
        foreach (var band in standaloneBands)
        {
            WriteSubnet(sb, band, failovers, "");
        }

        // Static hosts (devices with static IP on this server's subnets)
        var bandIds = ipBands.Select(b => b.Id).ToList();
        if (bandIds.Any())
        {
            // Get IP addresses in static ranges belonging to this server's bands
            var staticIpAddressIds = await _db.IpAddresses
                .IgnoreQueryFilters()
                .Where(a => !a.Deleted && a.IpRangeId != null)
                .Where(a => _db.IpRanges
                    .IgnoreQueryFilters()
                    .Any(r => !r.Deleted && !r.Dynamic && r.Id == a.IpRangeId && bandIds.Contains(r.IpBandId)))
                .Select(a => a.Id)
                .ToListAsync();

            var staticHosts = await _db.DeviceInterfaces
                .IgnoreQueryFilters()
                .Where(i => !i.Deleted && i.IpAddressId != null && i.MacAddressId != null
                    && staticIpAddressIds.Contains(i.IpAddressId!.Value))
                .Include(i => i.IpAddress)
                .Include(i => i.MacAddress)
                .Include(i => i.Hostname).ThenInclude(h => h!.DnsDomain)
                .OrderBy(i => i.IpAddress!.AddressNorm)
                .ToListAsync();

            var idx = 0;
            foreach (var host in staticHosts)
            {
                idx++;
                var hostName = host.Hostname != null
                    ? $"{host.Hostname.Name}{(host.Hostname.DnsDomain != null ? "." + host.Hostname.DnsDomain.Domain : "")}"
                    : null;
                sb.AppendLine($"host static-{idx:D7} {{");
                if (hostName != null)
                    sb.AppendLine($"  option host-name \"{hostName}\";");
                sb.AppendLine($"  hardware ethernet {host.MacAddress!.Address};");
                sb.AppendLine($"  fixed-address {host.IpAddress!.Address};");
                sb.AppendLine("}");
            }
        }

        return sb.ToString();
    }

    private static void WriteSubnet(StringBuilder sb, IpBand band, List<DhcpFailover> failovers, string indent)
    {
        // Calculate subnet mask from CIDR
        var mask = CidrToMask(band.Cidr);

        sb.AppendLine($"{indent}subnet {band.IpAddress} netmask {mask} {{");

        if (band.Gateway != null)
            sb.AppendLine($"{indent}  option routers {band.Gateway};");

        if (band.DhcpPriDns != null || band.DhcpSecDns != null)
        {
            var dns = string.Join(", ", new[] { band.DhcpPriDns, band.DhcpSecDns }.Where(d => d != null));
            sb.AppendLine($"{indent}  option domain-name-servers {dns};");
        }

        if (band.DhcpDnsSuffix != null)
            sb.AppendLine($"{indent}  option domain-name \"{band.DhcpDnsSuffix}\";");

        if (band.DhcpLeaseTime.HasValue)
        {
            sb.AppendLine($"{indent}  default-lease-time {band.DhcpLeaseTime};");
            sb.AppendLine($"{indent}  max-lease-time {band.DhcpLeaseTime};");
        }

        if (band.DhcpRenewal.HasValue)
            sb.AppendLine($"{indent}  option dhcp-renewal-time {band.DhcpRenewal};");

        if (band.DhcpRebinding.HasValue)
            sb.AppendLine($"{indent}  option dhcp-rebinding-time {band.DhcpRebinding};");

        // DDNS key zone
        if (band.DdnsKey != null)
        {
            sb.AppendLine($"{indent}  zone {band.DhcpDnsSuffix ?? "local"}. {{");
            sb.AppendLine($"{indent}    key {band.DdnsKey.Name};");
            sb.AppendLine($"{indent}  }}");
        }

        // Parameter sets assigned to this subnet
        foreach (var bps in band.DhcpParameterSets)
        {
            var ps = bps.ParameterSet;
            if (!ps.IsOptionSet)
            {
                foreach (var param in ps.Params)
                {
                    var val = param.Value ?? param.Parameter.Value;
                    if (val != null)
                        sb.AppendLine($"{indent}  {param.Parameter.Name} {val};");
                }
            }
            else
            {
                foreach (var opt in ps.Options)
                {
                    if (opt.Value != null)
                        sb.AppendLine($"{indent}  option {opt.Option.Name} {opt.Value};");
                }
            }
        }

        // Ranges (pools)
        var dynamicRanges = band.IpRanges.Where(r => r.Dynamic).ToList();
        if (dynamicRanges.Any())
        {
            if (band.FailoverId.HasValue)
            {
                var fo = failovers.FirstOrDefault(f => f.Id == band.FailoverId);
                sb.AppendLine($"{indent}  pool {{");
                if (fo != null)
                    sb.AppendLine($"{indent}    failover peer \"{fo.Name}\";");
                foreach (var range in dynamicRanges)
                {
                    sb.AppendLine($"{indent}    range {range.Begin} {range.End};");
                    if (range.DhcpLeaseTime.HasValue)
                        sb.AppendLine($"{indent}    default-lease-time {range.DhcpLeaseTime};");
                }
                sb.AppendLine($"{indent}  }}");
            }
            else
            {
                foreach (var range in dynamicRanges)
                {
                    sb.AppendLine($"{indent}  range {range.Begin} {range.End};");
                }
            }
        }

        sb.AppendLine($"{indent}}}");
        sb.AppendLine();
    }

    /// <summary>
    /// Get server name by ID (for file naming).
    /// </summary>
    public async Task<string?> GetServerNameAsync(int serverId)
    {
        var server = await _db.DhcpServers.FindAsync(serverId);
        return server?.Name;
    }

    /// <summary>
    /// Generate NWL (Network List) for a DHCP server.
    /// Format: subnet/CIDR:mainServer:backupServer:sharedNetwork:location:customer
    /// </summary>
    public async Task<string> GenerateNwlAsync(int serverId)
    {
        var server = await _db.DhcpServers.FindAsync(serverId);
        if (server == null) return string.Empty;

        var ipBands = await _db.IpBands
            .IgnoreQueryFilters()
            .Where(b => !b.Deleted && b.DhcpMainServerId == serverId)
            .Include(b => b.DhcpMainServer)
            .Include(b => b.DhcpBackupServer)
            .Include(b => b.SharedNetwork)
            .Include(b => b.Zone).ThenInclude(z => z!.Node)
            .Include(b => b.Zone).ThenInclude(z => z!.Customer)
            .Include(b => b.Network).ThenInclude(n => n.RoutingDomain).ThenInclude(r => r!.Customer)
            .OrderBy(b => b.IpAddress)
            .ToListAsync();

        var sb = new StringBuilder();
        foreach (var band in ipBands)
        {
            var subnet = $"{band.IpAddress}/{band.Cidr}";
            var mainServer = band.DhcpMainServer?.Name ?? "";
            var backupServer = band.DhcpBackupServer?.Name ?? "";

            // SharedNetwork name — quote if contains spaces
            var snName = band.SharedNetwork?.Name ?? "";
            if (snName.Contains(' '))
                snName = $"\"{snName}\"";

            // Location from Zone → Node, fallback to Network → RoutingDomain → Node
            var location = band.Zone?.Node?.Name
                ?? band.Network?.RoutingDomain?.Node?.Name
                ?? "";

            // Customer from Zone, fallback to Network → RoutingDomain
            var customer = band.Zone?.Customer?.Name
                ?? band.Network?.RoutingDomain?.Customer?.Name
                ?? "";

            sb.AppendLine($"{subnet}:{mainServer}:{backupServer}:{snName}:{location}:{customer}");
        }

        return sb.ToString();
    }

    private static string CidrToMask(int cidr)
    {
        if (cidr < 0 || cidr > 32) return "255.255.255.0";
        var mask = cidr == 0 ? 0 : uint.MaxValue << (32 - cidr);
        var bytes = BitConverter.GetBytes(mask);
        if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
        return new IPAddress(bytes).ToString();
    }
}
