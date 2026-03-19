using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;
using GlobalTechDDI.Api.Services;

namespace GlobalTechDDI.Api.Controllers;

[ApiController]
[Route("api/scheduled-tasks")]
[Authorize]
public class ScheduledTasksController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ExportSchedulerService _scheduler;

    public ScheduledTasksController(AppDbContext db, ExportSchedulerService scheduler)
    {
        _db = db;
        _scheduler = scheduler;
    }

    [HttpGet]
    public async Task<ActionResult<List<ScheduledTask>>> GetAll(
        [FromQuery] string? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.ScheduledTasks.AsQueryable();
        if (!string.IsNullOrEmpty(type))
            query = query.Where(t => t.TaskType == type);

        var total = await query.CountAsync();
        Response.Headers["X-Total-Count"] = total.ToString();

        return await query.OrderBy(t => t.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ScheduledTask>> Get(int id)
    {
        var task = await _db.ScheduledTasks.FindAsync(id);
        return task == null ? NotFound() : Ok(task);
    }

    [HttpPost]
    public async Task<ActionResult<ScheduledTask>> Create(ScheduledTask task)
    {
        if (string.IsNullOrWhiteSpace(task.Name))
            return BadRequest(new { error = "Task name is required" });

        task.CreatedAt = DateTime.UtcNow;
        _db.ScheduledTasks.Add(task);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, ScheduledTask task)
    {
        if (id != task.Id) return BadRequest();
        _db.Entry(task).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var task = await _db.ScheduledTasks.FindAsync(id);
        if (task == null) return NotFound();
        _db.ScheduledTasks.Remove(task);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id}/run")]
    public async Task<IActionResult> RunNow(int id)
    {
        var task = await _db.ScheduledTasks.FindAsync(id);
        if (task == null) return NotFound();

        var result = await _scheduler.RunTaskNowAsync(id);

        // Reload task to get updated status
        await _db.Entry(task).ReloadAsync();

        return Ok(new
        {
            task.Id,
            task.Name,
            task.TaskType,
            task.Status,
            task.LastRun,
            task.LastResult,
            task.NextRun,
            result.FilesWritten,
            result.OutputPath
        });
    }
}
