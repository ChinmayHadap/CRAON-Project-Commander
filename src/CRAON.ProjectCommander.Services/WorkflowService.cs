using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Contracts;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.Services;

public class WorkflowService : IWorkflowService
{
    private readonly AppDbContext _context;
    private readonly IIdService _idService;
    private readonly ITaskService _taskService;
    private readonly INatClient _natClient;

    public WorkflowService(
        AppDbContext context,
        IIdService idService,
        ITaskService taskService,
        INatClient natClient)
    {
        _context = context;
        _idService = idService;
        _taskService = taskService;
        _natClient = natClient;
    }

    public async Task<string> ImportPlanAsync(ProjectPlanV1 plan)
    {
        var mode = plan.Mode?.ToLower() ?? "create";
        Project? project = null;

        // Handle project - update or create
        if (!string.IsNullOrEmpty(plan.Project.ProjectId))
        {
            // Try to find existing project
            project = await _context.Projects
                .FirstOrDefaultAsync(p => p.ProjectId == plan.Project.ProjectId);

            if (project != null)
            {
                // UPDATE existing project
                project.Name = plan.Project.Name;
                project.Client = plan.Project.Client;
                project.Priority = plan.Project.Priority;
                project.UpdatedAt = DateTime.UtcNow.ToString("o");
            }
            else if (mode == "update")
            {
                throw new Exception($"Project {plan.Project.ProjectId} not found and mode is 'update'");
            }
        }

        if (project == null)
        {
            // CREATE new project
            project = new Project
            {
                ProjectId = _idService.NextProjectId(),
                Name = plan.Project.Name,
                Client = plan.Project.Client,
                Priority = plan.Project.Priority,
                Status = "Planned",
                CreatedAt = DateTime.UtcNow.ToString("o"),
                UpdatedAt = DateTime.UtcNow.ToString("o")
            };

            _context.Projects.Add(project);
            await _context.SaveChangesAsync();
        }

        // Handle tasks
        int sortOrder = 0;
        int tasksCreated = 0;
        int tasksUpdated = 0;

        foreach (var planTask in plan.Tasks)
        {
            TaskItem? task = null;

            // Try to find existing task by ID
            if (!string.IsNullOrEmpty(planTask.TaskId))
            {
                task = await _context.Tasks
                    .FirstOrDefaultAsync(t => t.TaskId == planTask.TaskId);
            }

            if (task != null)
            {
                // UPDATE existing task
                task.Title = planTask.Title;
                task.Priority = planTask.Priority;
                task.UpdatedAt = DateTime.UtcNow.ToString("o");
                await _taskService.UpdateTaskAsync(task);
                tasksUpdated++;
            }
            else if (mode != "update")
            {
                // CREATE new task (for create or upsert mode)
                task = await CreateTaskFromPlanAsync(planTask, project.ProjectId, null, sortOrder++);
                tasksCreated++;
            }
            else
            {
                throw new Exception($"Task {planTask.TaskId} not found and mode is 'update'");
            }

            // Handle subtasks
            if (task != null)
            {
                int subSortOrder = 0;
                foreach (var subTask in planTask.Subtasks)
                {
                    TaskItem? subtask = null;

                    // Try to find existing subtask by ID
                    if (!string.IsNullOrEmpty(subTask.TaskId))
                    {
                        subtask = await _context.Tasks
                            .FirstOrDefaultAsync(t => t.TaskId == subTask.TaskId);
                    }

                    if (subtask != null)
                    {
                        // UPDATE existing subtask
                        subtask.Title = subTask.Title;
                        subtask.Priority = subTask.Priority;
                        subtask.UpdatedAt = DateTime.UtcNow.ToString("o");
                        await _taskService.UpdateTaskAsync(subtask);
                        tasksUpdated++;
                    }
                    else if (mode != "update")
                    {
                        // CREATE new subtask
                        await CreateTaskFromPlanAsync(subTask, project.ProjectId, task.TaskId, subSortOrder++);
                        tasksCreated++;
                    }
                }
            }
        }

        await _context.SaveChangesAsync();

        return $"Import completed: {tasksCreated} created, {tasksUpdated} updated";
    }

    private async Task<TaskItem> CreateTaskFromPlanAsync(ProjectPlanTask planTask, string projectId, string? parentTaskId, int sortOrder)
    {
        var task = new TaskItem
        {
            ProjectId = projectId,
            ParentTaskId = parentTaskId,
            Title = planTask.Title,
            Priority = planTask.Priority,
            Status = "To Do",
            SortOrder = sortOrder
        };

        return await _taskService.CreateTaskAsync(task);
    }

    public async Task FillRemarkAsync(string taskId)
    {
        var task = await _taskService.GetTaskAsync(taskId);
        if (task == null) return;

        // Check if NAT is enabled
        var natEnabled = await _context.Settings
            .FirstOrDefaultAsync(s => s.Key == "nat.enabled");
        
        if (natEnabled?.Value != "true") return;

        // Build task JSON
        var taskJson = JsonSerializer.Serialize(new
        {
            schema = "craon.task.v1",
            task_id = task.TaskId,
            title = task.Title,
            status = task.Status,
            priority = task.Priority,
            notes = task.Notes,
            assignee = task.Assignee
        });

        // Call NAT
        var response = await _natClient.GenerateAsync<NatTaskRemarkV1>(taskJson);
        
        if (response.Value != null)
        {
            // Apply next_actions
            NatActionApplier.Apply(task, response.Value);
            await _taskService.UpdateTaskAsync(task);

            // Log NAT run
            var natRun = new NatRun
            {
                EntityType = "task",
                EntityId = taskId,
                RequestJson = taskJson,
                ResponseJson = JsonSerializer.Serialize(response.Value),
                Schema = response.Value.Schema,
                Confidence = response.Value.Confidence,
                CreatedAt = DateTime.UtcNow.ToString("o")
            };

            _context.NatRuns.Add(natRun);
            await _context.SaveChangesAsync();

            // Log activity
            var activity = new TaskActivity
            {
                ActivityId = _idService.NextActivityId(),
                TaskId = taskId,
                EventType = "NAT_APPLY",
                OldValue = "",
                NewValue = response.Value.Remark,
                CreatedAt = DateTime.UtcNow.ToString("o")
            };

            _context.TaskActivities.Add(activity);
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
            completed = tasks.Count(t => t.Status == "Done"),
            in_progress = tasks.Count(t => t.Status == "In Progress"),
            blocked = tasks.Count(t => t.Status == "Blocked"),
            p1_open = tasks.Count(t => t.Priority == "P1" && t.Status != "Done")
        };

        return JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true });
    }
}
