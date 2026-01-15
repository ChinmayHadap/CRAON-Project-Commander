using System;
using Microsoft.EntityFrameworkCore;
using CRAON.ProjectCommander.Core.Enums;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Data;

using Microsoft.Extensions.Logging;

namespace CRAON.ProjectCommander.Services;

public class TaskService : ITaskService
{
    private readonly AppDbContext _context;
    private readonly IIdService _idService;
    private readonly ILogger<TaskService> _logger;

    public TaskService(AppDbContext context, IIdService idService, ILogger<TaskService> logger)
    {
        _context = context;
        _idService = idService;
        _logger = logger;
    }

    public async Task<TaskItem> CreateTaskAsync(TaskItem task)
    {
        // Generate ID if not provided
        if (string.IsNullOrEmpty(task.TaskId))
        {
            task.TaskId = _idService.NextTaskId();
        }

        // Set timestamps
        var now = DateTime.UtcNow;
        task.CreatedAt = now;
        task.UpdatedAt = now;

        _logger.LogInformation("Creating task {TaskId}: {Title}", task.TaskId, task.Title);
        _context.Tasks.Add(task);
        
        // Log activity (added in same transaction)
        AddActivity(task.TaskId, "CREATE", "", $"Created task: {task.Title}");
        
        // Single save for both task and activity
        await _context.SaveChangesAsync();

        return task;
    }

    public async Task<TaskItem?> GetTaskAsync(string taskId)
    {
        return await _context.Tasks.FirstOrDefaultAsync(t => t.TaskId == taskId);
    }

    public async Task<List<TaskItem>> ListTasksAsync(string? projectId = null, ProjectTaskStatus? status = null, Priority? priority = null)
    {
        var query = _context.Tasks.AsQueryable();

        if (!string.IsNullOrEmpty(projectId))
            query = query.Where(t => t.ProjectId == projectId);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        if (priority.HasValue)
            query = query.Where(t => t.Priority == priority.Value);

        return await query.OrderBy(t => t.SortOrder).ToListAsync();
    }

    public async Task UpdateTaskAsync(TaskItem task)
    {
        task.UpdatedAt = DateTime.UtcNow;
        _logger.LogInformation("Updating task {TaskId}", task.TaskId);
        _context.Tasks.Update(task);
        
        // Log activity (added in same transaction)
        AddActivity(task.TaskId, "UPDATE", "", $"Updated task: {task.Title}");
        
        // Single save for both task and activity
        await _context.SaveChangesAsync();
    }

    public async Task DeleteTaskAsync(string taskId)
    {
        var task = await GetTaskAsync(taskId);
        if (task != null)
        {
            _logger.LogInformation("Deleting task {TaskId}", taskId);
            _context.Tasks.Remove(task);
            await _context.SaveChangesAsync();
        }
    }

    public async Task MoveTaskAsync(string taskId, ProjectTaskStatus newStatus, int newSortOrder)
    {
        var task = await GetTaskAsync(taskId);
        if (task != null)
        {
            var oldStatus = task.Status;
            task.Status = newStatus;
            task.SortOrder = newSortOrder;
            task.UpdatedAt = DateTime.UtcNow;

            _logger.LogInformation("Moving task {TaskId} to status {Status}", taskId, newStatus);
            _context.Tasks.Update(task);
            
            // Log activity (added in same transaction)
            AddActivity(taskId, "STATUS_CHANGE", oldStatus.ToString(), newStatus.ToString());
            
            // Single save for both task and activity
            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Adds an activity record to the context without saving.
    /// Call SaveChangesAsync() after this to persist.
    /// </summary>
    private void AddActivity(string taskId, string eventType, string oldValue, string newValue)
    {
        var activity = new TaskActivity
        {
            ActivityId = _idService.NextActivityId(),
            TaskId = taskId,
            EventType = eventType,
            OldValue = oldValue,
            NewValue = newValue,
            CreatedAt = DateTime.UtcNow
        };

        _context.TaskActivities.Add(activity);
    }
}
