using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Controllers;

// ════════════════════════════════════════════════════════════════════
// ACL Rules
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/acl-rules")]
[Authorize]
public class AclRulesController : ControllerBase
{
    private readonly AppDbContext _db;

    public AclRulesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<AclRule>>> GetAll(
        [FromQuery] int? vlanId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.AclRules
            .Include(r => r.Vlan)
            .Include(r => r.AclNameRef)
            .Include(r => r.PolicyRef)
            .AsQueryable();

        if (vlanId.HasValue)
            query = query.Where(r => r.VlanId == vlanId);

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        return await query.OrderBy(r => r.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<AclRule>> Get(int id)
    {
        var rule = await _db.AclRules
            .Include(r => r.Vlan)
            .Include(r => r.AclNameRef)
            .Include(r => r.PolicyRef)
            .FirstOrDefaultAsync(r => r.Id == id);
        return rule == null ? NotFound() : Ok(rule);
    }

    [HttpPost]
    public async Task<ActionResult<AclRule>> Create(AclRule rule)
    {
        rule.Timestamp = DateTime.UtcNow;
        _db.AclRules.Add(rule);
        await _db.SaveChangesAsync();

        await _db.Entry(rule).Reference(r => r.Vlan).LoadAsync();
        await _db.Entry(rule).Reference(r => r.AclNameRef).LoadAsync();
        await _db.Entry(rule).Reference(r => r.PolicyRef).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = rule.Id }, rule);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, AclRule rule)
    {
        if (id != rule.Id) return BadRequest();
        rule.Timestamp = DateTime.UtcNow;
        _db.Entry(rule).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var rule = await _db.AclRules.FindAsync(id);
        if (rule == null) return NotFound();
        rule.Deleted = true;
        rule.Timestamp = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// ACL Names (reference)
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/acl-names")]
[Authorize]
public class AclNamesController : ControllerBase
{
    private readonly AppDbContext _db;

    public AclNamesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<AclName>>> GetAll()
        => await _db.AclNames.OrderBy(n => n.Name).ToListAsync();

    [HttpPost]
    public async Task<ActionResult<AclName>> Create(AclName name)
    {
        _db.AclNames.Add(name);
        await _db.SaveChangesAsync();
        return Ok(name);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var name = await _db.AclNames.FindAsync(id);
        if (name == null) return NotFound();
        _db.AclNames.Remove(name);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// ACL Policies (reference)
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/acl-policies")]
[Authorize]
public class AclPoliciesController : ControllerBase
{
    private readonly AppDbContext _db;

    public AclPoliciesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<AclPolicy>>> GetAll()
        => await _db.AclPolicies.OrderBy(p => p.Policy).ToListAsync();
}
