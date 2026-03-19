using Microsoft.EntityFrameworkCore;
using GlobalTechDDI.Api.Data;
using GlobalTechDDI.Api.Models;

namespace GlobalTechDDI.Api.Services;

/// <summary>
/// Background service that checks for scheduled export tasks and executes them
/// based on their cron expressions. Runs on a configurable timer (default: every 60 seconds).
///
/// Supports task types: DhcpExport, DnsExport, RadiusExport.
/// Also provides RunTaskNowAsync for on-demand execution from the API.
/// </summary>
public class ExportSchedulerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IEnumerable<IExportTaskHandler> _handlers;
    private readonly ILogger<ExportSchedulerService> _logger;
    private readonly TimeSpan _checkInterval;

    public ExportSchedulerService(
        IServiceScopeFactory scopeFactory,
        IEnumerable<IExportTaskHandler> handlers,
        ILogger<ExportSchedulerService> logger,
        IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _handlers = handlers;
        _logger = logger;
        _checkInterval = TimeSpan.FromSeconds(
            configuration.GetValue("ExportSettings:SchedulerIntervalSeconds", 60));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Export scheduler started, checking every {Interval}s", _checkInterval.TotalSeconds);

        // Wait a bit for the application to fully start
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckAndRunDueTasksAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in export scheduler loop");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }

        _logger.LogInformation("Export scheduler stopped");
    }

    private async Task CheckAndRunDueTasksAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;

        // Find enabled tasks that are due (NextRun <= now) and not currently running
        var dueTasks = await db.ScheduledTasks
            .Where(t => t.Enabled && t.Status != "Running" && t.NextRun != null && t.NextRun <= now)
            .ToListAsync(ct);

        foreach (var task in dueTasks)
        {
            ct.ThrowIfCancellationRequested();
            await ExecuteTaskAsync(db, task, ct);
        }
    }

    /// <summary>
    /// Execute a specific scheduled task immediately. Used by both the scheduler loop
    /// and the RunNow API endpoint.
    /// </summary>
    public async Task<ExportTaskResult> RunTaskNowAsync(int taskId, CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var task = await db.ScheduledTasks.FindAsync(new object[] { taskId }, ct);
        if (task == null)
            return new ExportTaskResult { Success = false, Message = "Task not found" };

        return await ExecuteTaskAsync(db, task, ct);
    }

    private async Task<ExportTaskResult> ExecuteTaskAsync(AppDbContext db, ScheduledTask task, CancellationToken ct)
    {
        var handler = _handlers.FirstOrDefault(h =>
            string.Equals(h.TaskType, task.TaskType, StringComparison.OrdinalIgnoreCase));

        if (handler == null)
        {
            _logger.LogWarning("No handler registered for task type '{Type}'", task.TaskType);
            task.Status = "Failed";
            task.LastResult = $"No handler for task type '{task.TaskType}'";
            task.LastRun = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return new ExportTaskResult { Success = false, Message = task.LastResult };
        }

        _logger.LogInformation("Starting task '{Name}' (type={Type}, id={Id})",
            task.Name, task.TaskType, task.Id);

        task.Status = "Running";
        task.LastRun = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        ExportTaskResult result;
        try
        {
            result = await handler.ExecuteAsync(task.Config, ct);
        }
        catch (OperationCanceledException)
        {
            task.Status = "Failed";
            task.LastResult = "Task was cancelled";
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Task '{Name}' failed", task.Name);
            result = new ExportTaskResult { Success = false, Message = ex.Message };
        }

        task.Status = result.Success ? "Success" : "Failed";
        task.LastResult = result.Message;

        // Calculate next run from cron expression
        if (!string.IsNullOrEmpty(task.CronExpression))
        {
            task.NextRun = CalculateNextRun(task.CronExpression);
        }

        await db.SaveChangesAsync(ct);

        _logger.LogInformation("Task '{Name}' finished: {Status} — {Message}",
            task.Name, task.Status, result.Message);

        return result;
    }

    /// <summary>
    /// Parse a simple cron expression and calculate the next run time.
    /// Supports standard 5-field cron: minute hour day-of-month month day-of-week
    /// Also supports shorthand: @daily, @hourly, @weekly
    /// </summary>
    internal static DateTime? CalculateNextRun(string cronExpression)
    {
        var now = DateTime.UtcNow;

        // Handle shorthand expressions
        return cronExpression.Trim().ToLowerInvariant() switch
        {
            "@hourly" => new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc).AddHours(1),
            "@daily" => now.Date.AddDays(1),
            "@weekly" => now.Date.AddDays(7 - (int)now.DayOfWeek),
            "@monthly" => new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1),
            _ => ParseStandardCron(cronExpression, now)
        };
    }

    private static DateTime? ParseStandardCron(string cron, DateTime now)
    {
        // Simple cron parser: minute hour day-of-month month day-of-week
        var parts = cron.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 5) return now.AddHours(1); // fallback

        var minute = ParseCronField(parts[0], 0, 59);
        var hour = ParseCronField(parts[1], 0, 23);

        // For simple cases (specific minute + hour), calculate next occurrence
        if (minute.HasValue && hour.HasValue)
        {
            var next = new DateTime(now.Year, now.Month, now.Day, hour.Value, minute.Value, 0, DateTimeKind.Utc);
            if (next <= now) next = next.AddDays(1);
            return next;
        }

        // For wildcard minute + specific hour
        if (!minute.HasValue && hour.HasValue)
        {
            var next = new DateTime(now.Year, now.Month, now.Day, hour.Value, 0, 0, DateTimeKind.Utc);
            if (next <= now) next = next.AddDays(1);
            return next;
        }

        // For specific minute + wildcard hour (run every hour at that minute)
        if (minute.HasValue && !hour.HasValue)
        {
            var next = new DateTime(now.Year, now.Month, now.Day, now.Hour, minute.Value, 0, DateTimeKind.Utc);
            if (next <= now) next = next.AddHours(1);
            return next;
        }

        // Wildcard: run every hour
        return now.AddHours(1);
    }

    private static int? ParseCronField(string field, int min, int max)
    {
        if (field == "*") return null;

        // Handle */N (interval)
        if (field.StartsWith("*/") && int.TryParse(field[2..], out _))
            return null; // treat as wildcard for next-run calculation

        if (int.TryParse(field, out var val) && val >= min && val <= max)
            return val;

        return null;
    }
}
