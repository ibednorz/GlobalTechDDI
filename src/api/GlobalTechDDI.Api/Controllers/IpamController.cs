using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GlobalTechDDI.Api.Services;

namespace GlobalTechDDI.Api.Controllers;

[ApiController]
[Route("api/ipam")]
[Authorize]
public class IpamController : ControllerBase
{
    private readonly IpamService _ipam;

    public IpamController(IpamService ipam) => _ipam = ipam;

    /// <summary>Full IPAM tree: RoutingDomain → Network → IpBand → IpRange</summary>
    [HttpGet("tree")]
    public async Task<ActionResult<List<IpamTreeNode>>> GetTree()
    {
        return Ok(await _ipam.GetTree());
    }

    /// <summary>Allocate next free IP from a range</summary>
    [HttpPost("/api/ipranges/{id}/allocate")]
    public async Task<IActionResult> Allocate(int id, [FromBody] AllocateRequest? request)
    {
        var ip = await _ipam.AllocateNextFreeIp(id, request?.Remark);
        if (ip == null)
            return BadRequest(new { error = "No free IP addresses available in this range" });
        return Ok(ip);
    }

    /// <summary>Split a range at a given IP</summary>
    [HttpPost("/api/ipranges/{id}/split")]
    public async Task<IActionResult> Split(int id, [FromBody] SplitRequest request)
    {
        if (string.IsNullOrEmpty(request.SplitAtIp) || !IpHelper.IsValidIpv4(request.SplitAtIp))
            return BadRequest(new { error = "Invalid split IP address" });

        var result = await _ipam.SplitRange(id, request.SplitAtIp);
        if (result == null)
            return BadRequest(new { error = "Cannot split: IP must be within the range (not at boundaries)" });

        return Ok(new { first = result.Value.first, second = result.Value.second });
    }

    /// <summary>Join two adjacent ranges</summary>
    [HttpPost("/api/ipranges/join")]
    public async Task<IActionResult> Join([FromBody] JoinRequest request)
    {
        var result = await _ipam.JoinRanges(request.RangeId1, request.RangeId2);
        if (result == null)
            return BadRequest(new { error = "Cannot join: ranges must be adjacent and in the same subnet" });
        return Ok(result);
    }

    /// <summary>Global search across IPs, hostnames, MACs</summary>
    [HttpGet("search")]
    public async Task<ActionResult<IpamSearchResult>> Search([FromQuery] string q)
    {
        return Ok(await _ipam.GlobalSearch(q));
    }
}
