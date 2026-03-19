using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Services;

public class IpamService
{
    private readonly AppDbContext _db;

    public IpamService(AppDbContext db) => _db = db;

    /// <summary>Check if a new range overlaps with existing ranges in the same IpBand</summary>
    public async Task<IpRange?> FindOverlappingRange(int ipBandId, long beginNorm, long endNorm, int? excludeRangeId = null)
    {
        return await _db.IpRanges
            .Where(r => r.IpBandId == ipBandId
                && r.BeginNorm <= endNorm
                && r.EndNorm >= beginNorm
                && (!excludeRangeId.HasValue || r.Id != excludeRangeId.Value))
            .FirstOrDefaultAsync();
    }

    /// <summary>Recalculate IpCountFree for a range based on registered IpAddresses</summary>
    public async Task UpdateFreeCount(int rangeId)
    {
        var range = await _db.IpRanges.FindAsync(rangeId);
        if (range == null) return;

        var registered = await _db.IpAddresses
            .Where(a => a.IpRangeId == rangeId && a.Registered)
            .CountAsync();

        range.IpCountFree = range.IpCount - registered;
        range.Timestamp = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    /// <summary>Allocate the next free IP from a range</summary>
    public async Task<IpAddress?> AllocateNextFreeIp(int rangeId, string? remark = null)
    {
        var range = await _db.IpRanges
            .Include(r => r.IpAddresses)
            .FirstOrDefaultAsync(r => r.Id == rangeId);

        if (range == null) return null;
        if (range.IpCountFree <= 0) return null;

        // Get all registered addresses in this range
        var usedAddresses = range.IpAddresses
            .Where(a => a.Registered)
            .Select(a => a.AddressNorm)
            .ToHashSet();

        // Find first free IP in range
        for (long ip = range.BeginNorm; ip <= range.EndNorm; ip++)
        {
            if (!usedAddresses.Contains(ip))
            {
                var ipAddr = new IpAddress
                {
                    Address = IpHelper.LongToIpv4(ip),
                    AddressNorm = ip,
                    IpRangeId = rangeId,
                    Registered = true,
                    Remark = remark,
                    Timestamp = DateTime.UtcNow
                };
                _db.IpAddresses.Add(ipAddr);
                range.IpCountFree--;
                range.Timestamp = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                return ipAddr;
            }
        }

        return null;
    }

    /// <summary>Split a range at a given IP address into two ranges</summary>
    public async Task<(IpRange first, IpRange second)?> SplitRange(int rangeId, string splitAtIp)
    {
        var range = await _db.IpRanges
            .Include(r => r.IpAddresses)
            .FirstOrDefaultAsync(r => r.Id == rangeId);

        if (range == null) return null;

        var splitNorm = IpHelper.Ipv4ToLong(splitAtIp);

        // splitAt must be within range (not at begin or end)
        if (splitNorm <= range.BeginNorm || splitNorm > range.EndNorm)
            return null;

        // First range: original begin to (splitAt - 1)
        var firstEnd = splitNorm - 1;
        var firstCount = (int)(firstEnd - range.BeginNorm + 1);

        // Second range: splitAt to original end
        var secondCount = (int)(range.EndNorm - splitNorm + 1);

        // Update original range to be the first half
        var originalEnd = range.End;
        var originalEndNorm = range.EndNorm;
        var originalIpCount = range.IpCount;

        range.End = IpHelper.LongToIpv4(firstEnd);
        range.EndNorm = firstEnd;
        range.IpCount = firstCount;
        range.Timestamp = DateTime.UtcNow;

        // Count registered IPs in each part
        var firstRegistered = range.IpAddresses.Count(a => a.Registered && a.AddressNorm <= firstEnd);
        range.IpCountFree = firstCount - firstRegistered;

        // Create second range
        var secondRange = new IpRange
        {
            Begin = splitAtIp,
            End = originalEnd,
            BeginNorm = splitNorm,
            EndNorm = originalEndNorm,
            IpBandId = range.IpBandId,
            IpCount = secondCount,
            Dynamic = range.Dynamic,
            TypeId = range.TypeId,
            NodeId = range.NodeId,
            DnsId = range.DnsId,
            Timestamp = DateTime.UtcNow
        };

        var secondRegistered = range.IpAddresses.Count(a => a.Registered && a.AddressNorm >= splitNorm);
        secondRange.IpCountFree = secondCount - secondRegistered;

        // Move IPs that belong to second range
        foreach (var ip in range.IpAddresses.Where(a => a.AddressNorm >= splitNorm).ToList())
        {
            ip.IpRange = secondRange;
        }

        _db.IpRanges.Add(secondRange);
        await _db.SaveChangesAsync();

        return (range, secondRange);
    }

    /// <summary>Join two adjacent ranges (must be in same IpBand and contiguous)</summary>
    public async Task<IpRange?> JoinRanges(int rangeId1, int rangeId2)
    {
        var range1 = await _db.IpRanges
            .Include(r => r.IpAddresses)
            .FirstOrDefaultAsync(r => r.Id == rangeId1);
        var range2 = await _db.IpRanges
            .Include(r => r.IpAddresses)
            .FirstOrDefaultAsync(r => r.Id == rangeId2);

        if (range1 == null || range2 == null) return null;
        if (range1.IpBandId != range2.IpBandId) return null;

        // Ensure they are ordered
        if (range1.BeginNorm > range2.BeginNorm)
            (range1, range2) = (range2, range1);

        // Must be adjacent (range1 end + 1 == range2 begin)
        if (range1.EndNorm + 1 != range2.BeginNorm)
            return null;

        // Expand range1 to cover both
        range1.End = range2.End;
        range1.EndNorm = range2.EndNorm;
        range1.IpCount = (int)(range1.EndNorm - range1.BeginNorm + 1);
        range1.Timestamp = DateTime.UtcNow;

        // Move IPs from range2 to range1
        foreach (var ip in range2.IpAddresses.ToList())
        {
            ip.IpRangeId = range1.Id;
        }

        var totalRegistered = range1.IpAddresses.Count(a => a.Registered)
            + range2.IpAddresses.Count(a => a.Registered);
        range1.IpCountFree = range1.IpCount - totalRegistered;

        // Soft-delete range2
        range2.Deleted = true;
        range2.Timestamp = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return range1;
    }

    /// <summary>Get full IPAM tree: RoutingDomains → Networks → IpBands → IpRanges</summary>
    public async Task<List<IpamTreeNode>> GetTree()
    {
        var routingDomains = await _db.RoutingDomains
            .Include(rd => rd.Networks.Where(n => !n.Deleted))
                .ThenInclude(n => n.IpBands.Where(b => !b.Deleted))
                    .ThenInclude(b => b.IpRanges.Where(r => !r.Deleted))
                        .ThenInclude(r => r.Type)
            .Include(rd => rd.Networks.Where(n => !n.Deleted))
                .ThenInclude(n => n.IpBands.Where(b => !b.Deleted))
                    .ThenInclude(b => b.Zone)
            .OrderBy(rd => rd.Name)
            .ToListAsync();

        return routingDomains.Select(rd => new IpamTreeNode
        {
            Id = rd.Id,
            Type = "routingDomain",
            Label = rd.Name,
            Description = rd.Description,
            Children = rd.Networks.OrderBy(n => n.BeginNorm).Select(n => new IpamTreeNode
            {
                Id = n.Id,
                Type = "network",
                Label = $"{n.IpAddress}/{n.Cidr}",
                Description = n.Name,
                IpInfo = new IpInfoDto { Cidr = n.Cidr },
                Children = n.IpBands.OrderBy(b => IpHelper.Ipv4ToLong(b.IpAddress)).Select(b => new IpamTreeNode
                {
                    Id = b.Id,
                    Type = "ipBand",
                    Label = $"{b.IpAddress}/{b.Cidr}",
                    Description = b.Zone?.Name,
                    IpInfo = new IpInfoDto
                    {
                        Cidr = b.Cidr,
                        Gateway = b.Gateway,
                        Broadcast = b.Broadcast,
                        Vlan = b.Vlan,
                        IpCount = b.IpCount
                    },
                    Children = b.IpRanges.OrderBy(r => r.BeginNorm).Select(r => new IpamTreeNode
                    {
                        Id = r.Id,
                        Type = "ipRange",
                        Label = $"{r.Begin} - {r.End}",
                        Description = r.Type?.Name,
                        IpInfo = new IpInfoDto
                        {
                            IpCount = r.IpCount,
                            IpCountFree = r.IpCountFree,
                            Dynamic = r.Dynamic
                        }
                    }).ToList()
                }).ToList()
            }).ToList()
        }).ToList();
    }

    /// <summary>Global search across IP addresses, hostnames, MACs</summary>
    public async Task<IpamSearchResult> GlobalSearch(string query)
    {
        var result = new IpamSearchResult();

        if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
            return result;

        var q = query.Trim();

        // Search IP addresses
        result.IpAddresses = await _db.IpAddresses
            .Include(a => a.IpRange)
            .Where(a => a.Address.Contains(q) || (a.Ipv6Address != null && a.Ipv6Address.Contains(q)))
            .Take(50)
            .ToListAsync();

        // Search ranges
        result.IpRanges = await _db.IpRanges
            .Include(r => r.Type)
            .Where(r => r.Begin.Contains(q) || r.End.Contains(q) || (r.Remark != null && r.Remark.Contains(q)))
            .Take(50)
            .ToListAsync();

        // Search networks
        result.Networks = await _db.Networks
            .Where(n => n.IpAddress.Contains(q) || (n.Name != null && n.Name.Contains(q)))
            .Take(50)
            .ToListAsync();

        // Search hostnames
        result.Hostnames = await _db.Hostnames
            .Where(h => h.Name.Contains(q))
            .Take(50)
            .ToListAsync();

        // Search MACs
        result.MacAddresses = await _db.MacAddresses
            .Where(m => m.Address.Contains(q))
            .Take(50)
            .ToListAsync();

        return result;
    }
}

// DTOs
public class IpamTreeNode
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? Description { get; set; }
    public IpInfoDto? IpInfo { get; set; }
    public List<IpamTreeNode> Children { get; set; } = [];
}

public class IpInfoDto
{
    public int? Cidr { get; set; }
    public string? Gateway { get; set; }
    public string? Broadcast { get; set; }
    public string? Vlan { get; set; }
    public int? IpCount { get; set; }
    public int? IpCountFree { get; set; }
    public bool? Dynamic { get; set; }
}

public class IpamSearchResult
{
    public List<IpAddress> IpAddresses { get; set; } = [];
    public List<IpRange> IpRanges { get; set; } = [];
    public List<Network> Networks { get; set; } = [];
    public List<Hostname> Hostnames { get; set; } = [];
    public List<MacAddress> MacAddresses { get; set; } = [];
}

public class AllocateRequest
{
    public string? Remark { get; set; }
}

public class SplitRequest
{
    public string SplitAtIp { get; set; } = string.Empty;
}

public class JoinRequest
{
    public int RangeId1 { get; set; }
    public int RangeId2 { get; set; }
}
