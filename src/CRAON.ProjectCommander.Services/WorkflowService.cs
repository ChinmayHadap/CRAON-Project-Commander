using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using CRAON.ProjectCommander.Core.Enums;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Contracts;
using CRAON.ProjectCommander.Core.Contracts.Import;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.Services;

public class WorkflowService : IWorkflowService
{
    private readonly AppDbContext _context;
    private readonly IIdService _idService;
    private readonly ITaskService _taskService;
    private readonly INatClient _natClient;
    private readonly IProjectPlanImportService _importService;

    public WorkflowService(
        AppDbContext context,
        IIdService idService,
        ITaskService taskService,
        INatClient natClient,
        IProjectPlanImportService importService)
    {
        _context = context;
        _idService = idService;
        _taskService = taskService;
        _natClient = natClient;
        _importService = importService;
    }

    public async Task<string> ImportPlanAsync(ProjectPlanV1 plan)
    {
        // 1. Map ProjectPlanV1 to ProjectPlanImportV1
        var importPlan = new ProjectPlanImportV1
        {
            Schema = plan.Schema,
            Mode = plan.Mode,
            Project = new ProjectImportV1
            {
                ProjectId = plan.Project.ProjectId,
                Name = plan.Project.Name,
                Client = plan.Project.Client,
                Priority = plan.Project.Priority,
                Status = plan.Project.Status // Pass through string, validated in service
            },
            Tasks = plan.Tasks.Select(MapTask).ToList()
        };

        // 2. Delegate to ProjectPlanImportService
        var result = await _importService.ImportPlanModelAsync(importPlan);

        if (!result.Success)
        {
            throw new Exception($"Import failed: {result.Message}");
        }

        return $"Import completed: {result.TasksCreated} created, {result.TasksUpdated} updated";
    }

    private TaskImportV1 MapTask(ProjectPlanTask t)
    {
        return new TaskImportV1
        {
            TaskId = t.TaskId,
            Title = t.Title,
            Priority = t.Priority,
            Status = t.Status, // Pass through
            Subtasks = t.Subtasks?.Select(MapTask).ToList()
        };
    }

    public async Task FillRemarkAsync(string taskId)
    {
        var task = await _context.Tasks.FirstOrDefaultAsync(t => t.TaskId == taskId);
        if (task == null) return;

        // Check if NAT is enabled
        var natEnabled = await _context.Settings
            .FirstOrDefaultAsync(s => s.Key == "nat.enabled");
        
        if (natEnabled?.Value != "true") return;

        // Build task JSON
        // Convert Enums to string for JSON payload
        var taskJson = JsonSerializer.Serialize(new
        {
            schema = "craon.task.v1",
            task_id = task.TaskId,
            title = task.Title,
            status = task.Status.ToString(), // "ToDo", "InProgress" etc.
            priority = task.Priority.ToString(),
            notes = task.Notes,
            assignee = task.Assignee
        });

        // Call NAT
        var response = await _natClient.GenerateAsync<NatTaskRemarkV1>(taskJson);
        
        if (response.Value != null)
        {
            // Apply next_actions
            NatActionApplier.Apply(task, response.Value);
            
            // Allow manual update of timestamp
            task.UpdatedAt = DateTime.UtcNow;

             // Log NAT run (added to context)
            var natRun = new NatRun
            {
                EntityType = "task",
                EntityId = taskId,
                RequestJson = taskJson,
                ResponseJson = JsonSerializer.Serialize(response.Value),
                Schema = response.Value.Schema,
                Confidence = response.Value.Confidence,
                CreatedAt = DateTime.UtcNow
            };
            _context.NatRuns.Add(natRun);

            // Log activity (added to context)
            var activity = new TaskActivity
            {
                ActivityId = _idService.NextActivityId(),
                TaskId = taskId,
                EventType = "NAT_APPLY",
                OldValue = "",
                NewValue = response.Value.Remark,
                CreatedAt = DateTime.UtcNow
            };
            _context.TaskActivities.Add(activity);
            
            // Also log standard update activity since we changed the task
            var updateActivity = new TaskActivity
            {
                 ActivityId = _idService.NextActivityId(),
                 TaskId = taskId,
                 EventType = "UPDATE",
                 OldValue = "",
                 NewValue = $"Updated via NAT: {response.Value.Remark}",
                 CreatedAt = DateTime.UtcNow
            };
            _context.TaskActivities.Add(updateActivity);

            // Single SaveChanges for Task Update, NatRun, and Activities
            await _context.SaveChangesAsync();
        }
    }

    public async Task<string> GenerateWeeklyReportAsync(string projectId, DateTime startDate, DateTime endDate)
    {
        // Get all tasks for the project
        var tasks = await _taskService.ListTasksAsync(projectId);

        // Build summary
        var summary = new
        {
            total_tasks = tasks.Count,
            completed = tasks.Count(t => t.Status == ProjectTaskStatus.Done),
            in_progress = tasks.Count(t => t.Status == ProjectTaskStatus.InProgress),
            blocked = tasks.Count(t => t.Status == ProjectTaskStatus.Blocked),
            p1_open = tasks.Count(t => t.Priority == Priority.P1 && t.Status != ProjectTaskStatus.Done)
        };

        return JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true });
    }
}
