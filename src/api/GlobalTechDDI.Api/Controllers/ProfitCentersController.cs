using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Controllers;

[ApiController]
[Route("api/profit-centers")]
[Authorize]
public class ProfitCentersController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProfitCentersController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<ProfitCenter>>> GetAll(
        [FromQuery] int? customerId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.ProfitCenters
            .Include(p => p.Customer)
            .AsQueryable();

        if (customerId.HasValue)
            query = query.Where(p => p.CustomerId == customerId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(p =>
                p.Code.Contains(search) ||
                (p.Name != null && p.Name.Contains(search)));

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        return await query.OrderBy(p => p.Code)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProfitCenter>> Get(int id)
    {
        var pc = await _db.ProfitCenters
            .Include(p => p.Customer)
            .FirstOrDefaultAsync(p => p.Id == id);
        return pc == null ? NotFound() : Ok(pc);
    }

    [HttpPost]
    public async Task<ActionResult<ProfitCenter>> Create(ProfitCenter pc)
    {
        if (string.IsNullOrWhiteSpace(pc.Code))
            return BadRequest(new { error = "Profit center code is required" });

        _db.ProfitCenters.Add(pc);
        await _db.SaveChangesAsync();
        await _db.Entry(pc).Reference(p => p.Customer).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = pc.Id }, pc);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, ProfitCenter pc)
    {
        if (id != pc.Id) return BadRequest();
        _db.Entry(pc).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var pc = await _db.ProfitCenters.FindAsync(id);
        if (pc == null) return NotFound();
        _db.ProfitCenters.Remove(pc);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
