using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;
using GlobalTechDDI.Api.Services;

namespace GlobalTechDDI.Api.Controllers;

// ════════════════════════════════════════════════════════════════════
// Nodes — full CRUD with tree hierarchy
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/admin/nodes")]
[Authorize]
public class AdminNodesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;

    public AdminNodesController(AppDbContext db, AuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpGet("tree")]
    public async Task<ActionResult> GetTree()
    {
        var nodes = await _db.Nodes
            .Include(n => n.Customer)
            .Include(n => n.Children)
            .OrderBy(n => n.Name)
            .ToListAsync();

        var roots = nodes.Where(n => n.ParentId == null).ToList();
        return Ok(roots.Select(BuildTreeNode).ToList());
    }

    private object BuildTreeNode(Node n)
    {
        return new
        {
            n.Id,
            n.Name,
            n.ParentId,
            n.CustomerId,
            CustomerName = n.Customer?.Name,
            n.Cn,
            n.Mail,
            n.External,
            n.Branch,
            Children = n.Children.Where(c => !c.Deleted).OrderBy(c => c.Name).Select(BuildTreeNode).ToList()
        };
    }

    [HttpGet]
    public async Task<ActionResult<List<Node>>> GetAll([FromQuery] string? search)
    {
        var q = _db.Nodes.Include(n => n.Customer).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(n => n.Name.Contains(search) || (n.Cn != null && n.Cn.Contains(search)));
        return await q.OrderBy(n => n.Name).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Node>> Get(int id)
    {
        var node = await _db.Nodes
            .Include(n => n.Customer)
            .Include(n => n.Children)
            .FirstOrDefaultAsync(n => n.Id == id);
        return node == null ? NotFound() : Ok(node);
    }

    [HttpPost]
    public async Task<ActionResult<Node>> Create(NodeDto dto)
    {
        var node = new Node
        {
            Name = dto.Name,
            ParentId = dto.ParentId,
            CustomerId = dto.CustomerId,
            Cn = dto.Cn,
            Mail = dto.Mail,
            External = dto.External,
            Branch = dto.Branch
        };
        _db.Nodes.Add(node);
        var auditEntries = _audit.BeforeSaveChanges(GetUserId(), GetUsername());
        await _db.SaveChangesAsync();
        await _audit.AfterSaveChanges(auditEntries);
        return CreatedAtAction(nameof(Get), new { id = node.Id }, node);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> Update(int id, NodeDto dto)
    {
        var node = await _db.Nodes.FindAsync(id);
        if (node == null) return NotFound();

        // Prevent circular hierarchy
        if (dto.ParentId == id) return BadRequest("Node cannot be its own parent");
        if (dto.ParentId.HasValue && await IsDescendant(id, dto.ParentId.Value))
            return BadRequest("Cannot set a descendant as parent (circular reference)");

        node.Name = dto.Name;
        node.ParentId = dto.ParentId;
        node.CustomerId = dto.CustomerId;
        node.Cn = dto.Cn;
        node.Mail = dto.Mail;
        node.External = dto.External;
        node.Branch = dto.Branch;

        var auditEntries = _audit.BeforeSaveChanges(GetUserId(), GetUsername());
        await _db.SaveChangesAsync();
        await _audit.AfterSaveChanges(auditEntries);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        var node = await _db.Nodes.FindAsync(id);
        if (node == null) return NotFound();

        node.Deleted = true;
        var auditEntries = _audit.BeforeSaveChanges(GetUserId(), GetUsername());
        await _db.SaveChangesAsync();
        await _audit.AfterSaveChanges(auditEntries);
        return NoContent();
    }

    [HttpPut("{id}/move")]
    public async Task<ActionResult> Move(int id, [FromBody] MoveNodeDto dto)
    {
        var node = await _db.Nodes.FindAsync(id);
        if (node == null) return NotFound();

        if (dto.NewParentId == id) return BadRequest("Node cannot be its own parent");
        if (dto.NewParentId.HasValue && await IsDescendant(id, dto.NewParentId.Value))
            return BadRequest("Cannot move to a descendant (circular reference)");

        node.ParentId = dto.NewParentId;
        var auditEntries = _audit.BeforeSaveChanges(GetUserId(), GetUsername());
        await _db.SaveChangesAsync();
        await _audit.AfterSaveChanges(auditEntries);
        return NoContent();
    }

    private async Task<bool> IsDescendant(int ancestorId, int checkId)
    {
        var current = await _db.Nodes.FindAsync(checkId);
        while (current != null)
        {
            if (current.Id == ancestorId) return true;
            if (current.ParentId == null) break;
            current = await _db.Nodes.FindAsync(current.ParentId);
        }
        return false;
    }

    private int? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null ? int.Parse(claim.Value) : null;
    }

    private string? GetUsername() => User.FindFirst(ClaimTypes.Name)?.Value;
}

// ════════════════════════════════════════════════════════════════════
// Customers — full CRUD
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/admin/customers")]
[Authorize]
public class AdminCustomersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;

    public AdminCustomersController(AppDbContext db, AuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpGet]
    public async Task<ActionResult<List<Customer>>> GetAll([FromQuery] string? search)
    {
        var q = _db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(c => c.Name.Contains(search) || (c.KdIdent != null && c.KdIdent.Contains(search)));
        return await q.OrderBy(c => c.Name).ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Customer>> Get(int id)
    {
        var customer = await _db.Customers
            .Include(c => c.Nodes.Where(n => !n.Deleted))
            .FirstOrDefaultAsync(c => c.Id == id);
        return customer == null ? NotFound() : Ok(customer);
    }

    [HttpPost]
    public async Task<ActionResult<Customer>> Create(CustomerDto dto)
    {
        if (await _db.Customers.AnyAsync(c => c.Name == dto.Name))
            return Conflict("Customer name already exists");

        var customer = new Customer
        {
            Name = dto.Name,
            KdIdent = dto.KdIdent,
            RadiusExport = dto.RadiusExport,
            DnsExport = dto.DnsExport,
            DhcpExport = dto.DhcpExport,
            DefaultZoneId = dto.DefaultZoneId
        };
        _db.Customers.Add(customer);
        var auditEntries = _audit.BeforeSaveChanges(GetUserId(), GetUsername());
        await _db.SaveChangesAsync();
        await _audit.AfterSaveChanges(auditEntries);
        return CreatedAtAction(nameof(Get), new { id = customer.Id }, customer);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> Update(int id, CustomerDto dto)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer == null) return NotFound();

        customer.Name = dto.Name;
        customer.KdIdent = dto.KdIdent;
        customer.RadiusExport = dto.RadiusExport;
        customer.DnsExport = dto.DnsExport;
        customer.DhcpExport = dto.DhcpExport;
        customer.DefaultZoneId = dto.DefaultZoneId;

        var auditEntries = _audit.BeforeSaveChanges(GetUserId(), GetUsername());
        await _db.SaveChangesAsync();
        await _audit.AfterSaveChanges(auditEntries);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer == null) return NotFound();

        // Check for dependencies
        var hasNodes = await _db.Nodes.AnyAsync(n => n.CustomerId == id && !n.Deleted);
        if (hasNodes) return BadRequest("Cannot delete customer with assigned nodes");

        _db.Customers.Remove(customer);
        var auditEntries = _audit.BeforeSaveChanges(GetUserId(), GetUsername());
        await _db.SaveChangesAsync();
        await _audit.AfterSaveChanges(auditEntries);
        return NoContent();
    }

    private int? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null ? int.Parse(claim.Value) : null;
    }

    private string? GetUsername() => User.FindFirst(ClaimTypes.Name)?.Value;
}

// ════════════════════════════════════════════════════════════════════
// Users & Roles management
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/admin/users")]
[Authorize]
public class AdminUsersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;

    public AdminUsersController(AppDbContext db, AuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpGet]
    public async Task<ActionResult> GetAll()
    {
        var users = await _db.Users
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.DisplayName,
                u.Email,
                u.IsActive,
                u.CreatedAt,
                u.LastLogin,
                NodeRoles = u.NodeRoles.Select(nr => new
                {
                    nr.Id,
                    nr.NodeId,
                    NodeName = nr.Node.Name,
                    nr.RoleId,
                    RoleName = nr.Role.Name
                })
            })
            .OrderBy(u => u.Username)
            .ToListAsync();
        return Ok(users);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult> Get(int id)
    {
        var user = await _db.Users
            .Where(u => u.Id == id)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.DisplayName,
                u.Email,
                u.IsActive,
                u.CreatedAt,
                u.LastLogin,
                NodeRoles = u.NodeRoles.Select(nr => new
                {
                    nr.Id,
                    nr.NodeId,
                    NodeName = nr.Node.Name,
                    nr.RoleId,
                    RoleName = nr.Role.Name
                })
            })
            .FirstOrDefaultAsync();
        return user == null ? NotFound() : Ok(user);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> Update(int id, UpdateUserDto dto)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        user.DisplayName = dto.DisplayName;
        user.Email = dto.Email;
        user.IsActive = dto.IsActive;

        var auditEntries = _audit.BeforeSaveChanges(GetUserId(), GetUsername());
        await _db.SaveChangesAsync();
        await _audit.AfterSaveChanges(auditEntries);
        return NoContent();
    }

    [HttpPut("{id}/reset-password")]
    public async Task<ActionResult> ResetPassword(int id, ResetPasswordDto dto)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── User-Node-Role assignments ──

    [HttpGet("{userId}/node-roles")]
    public async Task<ActionResult> GetNodeRoles(int userId)
    {
        var assignments = await _db.UserNodeRoles
            .Where(unr => unr.UserId == userId)
            .Include(unr => unr.Node)
            .Include(unr => unr.Role)
            .Select(unr => new
            {
                unr.Id,
                unr.UserId,
                unr.NodeId,
                NodeName = unr.Node.Name,
                unr.RoleId,
                RoleName = unr.Role.Name,
                unr.CreatedAt,
                unr.Editor
            })
            .OrderBy(x => x.NodeName)
            .ToListAsync();
        return Ok(assignments);
    }

    [HttpPost("{userId}/node-roles")]
    public async Task<ActionResult> AssignNodeRole(int userId, AssignNodeRoleDto dto)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId))
            return NotFound("User not found");
        if (!await _db.Nodes.AnyAsync(n => n.Id == dto.NodeId))
            return NotFound("Node not found");
        if (!await _db.Roles.AnyAsync(r => r.Id == dto.RoleId))
            return NotFound("Role not found");

        if (await _db.UserNodeRoles.AnyAsync(unr =>
                unr.UserId == userId && unr.NodeId == dto.NodeId && unr.RoleId == dto.RoleId))
            return Conflict("This assignment already exists");

        var unr = new UserNodeRole
        {
            UserId = userId,
            NodeId = dto.NodeId,
            RoleId = dto.RoleId,
            Editor = GetUsername()
        };
        _db.UserNodeRoles.Add(unr);
        var auditEntries = _audit.BeforeSaveChanges(GetUserId(), GetUsername());
        await _db.SaveChangesAsync();
        await _audit.AfterSaveChanges(auditEntries);
        return Ok(new { unr.Id });
    }

    [HttpDelete("{userId}/node-roles/{assignmentId}")]
    public async Task<ActionResult> RemoveNodeRole(int userId, int assignmentId)
    {
        var unr = await _db.UserNodeRoles
            .FirstOrDefaultAsync(x => x.Id == assignmentId && x.UserId == userId);
        if (unr == null) return NotFound();

        _db.UserNodeRoles.Remove(unr);
        var auditEntries = _audit.BeforeSaveChanges(GetUserId(), GetUsername());
        await _db.SaveChangesAsync();
        await _audit.AfterSaveChanges(auditEntries);
        return NoContent();
    }

    private int? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null ? int.Parse(claim.Value) : null;
    }

    private string? GetUsername() => User.FindFirst(ClaimTypes.Name)?.Value;
}

// ════════════════════════════════════════════════════════════════════
// Roles
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/admin/roles")]
[Authorize]
public class AdminRolesController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminRolesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<Role>>> GetAll()
        => await _db.Roles.OrderBy(r => r.Name).ToListAsync();

    [HttpGet("{id}")]
    public async Task<ActionResult<Role>> Get(int id)
    {
        var role = await _db.Roles.FindAsync(id);
        return role == null ? NotFound() : Ok(role);
    }

    [HttpPost]
    public async Task<ActionResult<Role>> Create(Role role)
    {
        if (await _db.Roles.AnyAsync(r => r.Name == role.Name))
            return Conflict("Role name already exists");

        role.Id = 0;
        _db.Roles.Add(role);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = role.Id }, role);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> Update(int id, Role updated)
    {
        var role = await _db.Roles.FindAsync(id);
        if (role == null) return NotFound();

        role.Name = updated.Name;
        role.WriteDeviceData = updated.WriteDeviceData;
        role.WriteMacAddress = updated.WriteMacAddress;
        role.WriteIpAddress = updated.WriteIpAddress;
        role.WriteHostname = updated.WriteHostname;
        role.WriteNetworkData = updated.WriteNetworkData;
        role.WriteDns = updated.WriteDns;
        role.WriteZone = updated.WriteZone;
        role.WriteVlan = updated.WriteVlan;
        role.DhcpWriteExport = updated.DhcpWriteExport;
        role.DhcpWriteServer = updated.DhcpWriteServer;
        role.DhcpWriteIpBand = updated.DhcpWriteIpBand;
        role.DhcpWriteIpRange = updated.DhcpWriteIpRange;
        role.WriteAdminArea = updated.WriteAdminArea;
        role.WriteRoutingDomain = updated.WriteRoutingDomain;
        role.AddNetwork = updated.AddNetwork;
        role.WriteRole = updated.WriteRole;
        role.WriteNode = updated.WriteNode;
        role.WriteUser = updated.WriteUser;
        role.DeleteNode = updated.DeleteNode;
        role.DeleteUser = updated.DeleteUser;
        role.AssignNode = updated.AssignNode;
        role.AssignUser = updated.AssignUser;
        role.DhcpDdnsKeys = updated.DhcpDdnsKeys;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        var role = await _db.Roles.FindAsync(id);
        if (role == null) return NotFound();

        if (await _db.UserNodeRoles.AnyAsync(unr => unr.RoleId == id))
            return BadRequest("Cannot delete role with active assignments");

        _db.Roles.Remove(role);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ════════════════════════════════════════════════════════════════════
// Audit Log
// ════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/admin/audit")]
[Authorize]
public class AuditController : ControllerBase
{
    private readonly AppDbContext _db;

    public AuditController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult> GetAll(
        [FromQuery] string? entity,
        [FromQuery] int? entityId,
        [FromQuery] int? userId,
        [FromQuery] string? operation,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var q = _db.AuditLogs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(entity))
            q = q.Where(a => a.EntityType == entity);
        if (entityId.HasValue)
            q = q.Where(a => a.EntityId == entityId.Value);
        if (userId.HasValue)
            q = q.Where(a => a.UserId == userId.Value);
        if (!string.IsNullOrWhiteSpace(operation))
            q = q.Where(a => a.Operation == operation);
        if (from.HasValue)
            q = q.Where(a => a.Timestamp >= from.Value);
        if (to.HasValue)
            q = q.Where(a => a.Timestamp <= to.Value);

        var total = await q.CountAsync();
        var items = await q
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    [HttpGet("entities")]
    public ActionResult GetEntityTypes()
    {
        var types = new[]
        {
            "Network", "IpBand", "IpRange", "IpAddress",
            "DnsDomain", "DnsRecord", "DdnsZone", "DdnsKey",
            "DhcpServer", "DhcpFailover", "SharedNetwork", "DhcpExport",
            "Device", "DeviceInterface", "MacAddress", "Hostname",
            "Node", "Customer", "RoutingDomain", "Zone",
            "AppUser", "Role", "UserNodeRole"
        };
        return Ok(types);
    }
}

// ════════════════════════════════════════════════════════════════════
// DTOs
// ════════════════════════════════════════════════════════════════════

public record NodeDto(
    string Name,
    int? ParentId,
    int? CustomerId,
    string? Cn,
    string? Mail,
    bool External,
    bool Branch
);

public record MoveNodeDto(int? NewParentId);

public record CustomerDto(
    string Name,
    string? KdIdent,
    bool RadiusExport,
    bool DnsExport,
    bool DhcpExport,
    int? DefaultZoneId
);

public record UpdateUserDto(string? DisplayName, string? Email, bool IsActive);
public record ResetPasswordDto(string NewPassword);
public record AssignNodeRoleDto(int NodeId, int RoleId);
