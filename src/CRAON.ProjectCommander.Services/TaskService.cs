using Microsoft.EntityFrameworkCore;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.Services;

public class TaskService : ITaskService
{
    private readonly AppDbContext _context;
    private readonly IIdService _idService;

    public TaskService(AppDbContext context, IIdService idService)
    {
        _context = context;
        _idService = idService;
    }

    public async Task<TaskItem> CreateTaskAsync(TaskItem task)
    {
        // Generate ID if not provided
        if (string.IsNullOrEmpty(task.TaskId))
        {
            task.TaskId = _idService.NextTaskId();
        }

        // Set timestamps
        var now = DateTime.UtcNow.ToString("o");
        task.CreatedAt = now;
        task.UpdatedAt = now;

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Log activity
        await LogActivityAsync(task.TaskId, "CREATE", "", $"Created task: {task.Title}");

        return task;
    }

    public async Task<TaskItem?> GetTaskAsync(string taskId)
    {
        return await _context.Tasks.FirstOrDefaultAsync(t => t.TaskId == taskId);
    }

    public async Task<List<TaskItem>> ListTasksAsync(string? projectId = null, string? status = null, string? priority = null)
    {
        var query = _context.Tasks.AsQueryable();

        if (!string.IsNullOrEmpty(projectId))
            query = query.Where(t => t.ProjectId == projectId);

        if (!string.IsNullOrEmpty(status))
            query = query.Where(t => t.Status == status);

        if (!string.IsNullOrEmpty(priority))
            query = query.Where(t => t.Priority == priority);

        return await query.OrderBy(t => t.SortOrder).ToListAsync();
    }

    public async Task UpdateTaskAsync(TaskItem task)
    {
        task.UpdatedAt = DateTime.UtcNow.ToString("o");
        _context.Tasks.Update(task);
        await _context.SaveChangesAsync();

        await LogActivityAsync(task.TaskId, "UPDATE", "", $"Updated task: {task.Title}");
    }

    public async Task DeleteTaskAsync(string taskId)
    {
        var task = await GetTaskAsync(taskId);
        if (task != null)
        {
            _context.Tasks.Remove(task);
            await _context.SaveChangesAsync();
        }
    }

    public async Task MoveTaskAsync(string taskId, string newStatus, int newSortOrder)
    {
        var task = await GetTaskAsync(taskId);
        if (task != null)
        {
            var oldStatus = task.Status;
            task.Status = newStatus;
            task.SortOrder = newSortOrder;
            task.UpdatedAt = DateTime.UtcNow.ToString("o");

            _context.Tasks.Update(task);
            await _context.SaveChangesAsync();

            await LogActivityAsync(taskId, "STATUS_CHANGE", oldStatus, newStatus);
        }
    }

    private async Task LogActivityAsync(string taskId, string eventType, string oldValue, string newValue)
    {
        var activity = new TaskActivity
        {
            ActivityId = _idService.NextActivityId(),
            TaskId = taskId,
            EventType = eventType,
            OldValue = oldValue,
            NewValue = newValue,
            CreatedAt = DateTime.UtcNow.ToString("o")
        };

        _context.TaskActivities.Add(activity);
        await _context.SaveChangesAsync();
    }
}
