using System.Globalization;
using System.Text.Json;
using CRAON.ProjectCommander.Core.Contracts.Import;
using CRAON.ProjectCommander.Core.Enums;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CRAON.ProjectCommander.Services;

public sealed partial class ProjectPlanImportService : IProjectPlanImportService
{
    private readonly AppDbContext _db;
    private readonly IIdService _idService;

    public ProjectPlanImportService(AppDbContext db, IIdService idService)
    {
        _db = db;
        _idService = idService;
    }

    public async Task<ProjectPlanBatchImportResult> ImportBatchAsync(string jsonLines)
    {
        var result = new ProjectPlanBatchImportResult();
        var lines = jsonLines.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var lineNumber = 0;

        foreach (var line in lines)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;

            try
            {
                // Clear change tracker to avoid EF tracking conflicts between imports
                _db.ChangeTracker.Clear();
                
                var importResult = await ImportAsync(line);
                if (importResult.Success)
                {
                    result.ProjectsImported++;
                    result.TotalTasksCreated += importResult.TasksCreated;
                    result.TotalTasksUpdated += importResult.TasksUpdated;
                }
                else
                {
                    result.ProjectsFailed++;
                    result.Errors.Add($"Line {lineNumber}: {importResult.Message}");
                }
            }
            catch (Exception ex)
            {
                result.ProjectsFailed++;
                result.Errors.Add($"Line {lineNumber}: {ex.Message}");
            }
        }

        result.Success = result.ProjectsImported > 0;
        result.Message = result.Success
            ? $"Batch import completed: {result.ProjectsImported} projects imported, {result.ProjectsFailed} failed. Tasks: {result.TotalTasksCreated} created, {result.TotalTasksUpdated} updated."
            : $"Batch import failed: {result.ProjectsFailed} projects failed. Check errors for details.";

        return result;
    }

    public async Task<ProjectPlanImportResult> ImportAsync(string json)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        ProjectPlanImportV1? plan;
        try
        {
            plan = JsonSerializer.Deserialize<ProjectPlanImportV1>(json, options);
        }
        catch (Exception ex)
        {
            return Fail($"Invalid JSON: {ex.Message}");
        }

        if (plan is null) return Fail("Invalid JSON: empty payload.");
        
        return await ImportPlanModelAsync(plan);
    }

    public async Task<ProjectPlanImportResult> ImportPlanModelAsync(ProjectPlanImportV1 plan)
    {
        if (!string.Equals(plan.Schema, "craon.project_plan.v1", StringComparison.Ordinal))
            return Fail("Invalid schema. Expected 'craon.project_plan.v1'.");

        if (plan.Tasks is null || plan.Tasks.Count == 0)
            return Fail("No tasks found. Provide at least one task in 'tasks'.");

        var mode = (plan.Mode ?? "create").Trim().ToLowerInvariant();
        if (mode is not ("create" or "update" or "upsert"))
            return Fail("Invalid mode. Allowed: create, update, upsert.");

        // Validate + normalize Project
        var p = plan.Project;
        p.Name = (p.Name ?? "").Trim();
        p.Client = (p.Client ?? "").Trim();
        p.Priority = (p.Priority ?? "").Trim();
        p.Status = string.IsNullOrWhiteSpace(p.Status) ? null : p.Status.Trim();

        if (string.IsNullOrWhiteSpace(p.Name)) return Fail("Project.name is required.");
        if (p.Name.Length > 200) return Fail("Project.name max 200 chars.");
        if (string.IsNullOrWhiteSpace(p.Client)) return Fail("Project.client is required.");
        
        // Parse Priority
        if (!Enum.TryParse<Priority>(p.Priority, true, out var projectPriority))
             return Fail("Project.priority must be P1, P2, P3.");

        // Parse Status
        ProjectStatus projectStatus = ProjectStatus.Planned;
        if (p.Status != null)
        {
             var statusStr = p.Status.Replace(" ", "", StringComparison.OrdinalIgnoreCase);
             if (!Enum.TryParse(statusStr, true, out projectStatus))
                 return Fail($"Project.status '{p.Status}' is invalid.");
        }

        // Load or create Project
        Project projectEntity;
        var now = DateTime.UtcNow;

        if (mode == "update")
        {
            if (string.IsNullOrWhiteSpace(p.ProjectId)) return Fail("project.projectId is required for update.");
            projectEntity = await _db.Projects.FirstOrDefaultAsync(x => x.ProjectId == p.ProjectId);
            if (projectEntity == null) return Fail($"Project not found: {p.ProjectId}");
        }
        else if (mode == "upsert" && !string.IsNullOrWhiteSpace(p.ProjectId))
        {
            projectEntity = await _db.Projects.FirstOrDefaultAsync(x => x.ProjectId == p.ProjectId)
                            ?? new Project { ProjectId = p.ProjectId! };
        }
        else
        {
            projectEntity = new Project { ProjectId = _idService.NextProjectId() };
        }

        // Apply project fields
        projectEntity.Name = p.Name;
        projectEntity.Client = p.Client;
        projectEntity.Priority = projectPriority;
        
        if (p.Status != null)
            projectEntity.Status = projectStatus;

        projectEntity.Description = p.Description ?? projectEntity.Description ?? "";

        // Handle creation time: if new (CreatedAt == minvalue) set it
        if (projectEntity.CreatedAt == default) projectEntity.CreatedAt = now;
        projectEntity.UpdatedAt = now;

        if (_db.Entry(projectEntity).State == EntityState.Detached) _db.Projects.Add(projectEntity);

        // Import tasks
        var created = 0;
        var updated = 0;
        var sort = 1;

        foreach (var t in plan.Tasks)
        {
            ImportTaskRecursive(projectEntity.ProjectId, null, t, mode, ref sort, ref created, ref updated, now);
        }

        await _db.SaveChangesAsync();

        return new ProjectPlanImportResult
        {
            Success = true,
            Message = $"Imported project {projectEntity.ProjectId}. Created: {created}, Updated: {updated}.",
            ProjectId = projectEntity.ProjectId,
            TasksCreated = created,
            TasksUpdated = updated
        };
    }

    private void ImportTaskRecursive(
        string projectId,
        string? parentTaskId,
        TaskImportV1 t,
        string mode,
        ref int sort,
        ref int created,
        ref int updated,
        DateTime now)
    {
        // Normalize
        t.Title = (t.Title ?? "").Trim();
        t.Priority = (t.Priority ?? "").Trim();
        t.Status = string.IsNullOrWhiteSpace(t.Status) ? null : t.Status.Trim();

        // Handle null/empty title
        if (string.IsNullOrWhiteSpace(t.Title))
        {
            t.Title = !string.IsNullOrWhiteSpace(t.TaskId) ? $"Task {t.TaskId}" : "Untitled Task";
        }

        if (t.Title.Length > 500)
            throw new InvalidOperationException("Task.title max 500 chars.");

        // Parse Priority
        if (!Enum.TryParse<Priority>(t.Priority, true, out var taskPriority))
            throw new InvalidOperationException($"Task.priority '{t.Priority}' invalid.");

        // Parse Status
        ProjectTaskStatus? taskStatus = null;
        if (t.Status != null)
        {
            var statusStr = t.Status.Replace(" ", "", StringComparison.OrdinalIgnoreCase);
            if (Enum.TryParse<ProjectTaskStatus>(statusStr, true, out var parsedStatus))
                taskStatus = parsedStatus;
            else
                throw new InvalidOperationException($"Task.status '{t.Status}' is invalid.");
        }

        // Parse due date
        DateTime? due = null;
        if (!string.IsNullOrWhiteSpace(t.DueDate))
        {
            if (DateTime.TryParse(t.DueDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var d))
                due = d;
            else
                throw new InvalidOperationException("Task.dueDate is not a valid date/ISO string.");
        }

        TaskItem entity;

        if (mode == "update")
        {
            if (string.IsNullOrWhiteSpace(t.TaskId))
                throw new InvalidOperationException("task.taskId is required for update mode.");

            entity = _db.Tasks.FirstOrDefault(x => x.TaskId == t.TaskId);
            if (entity == null)
                throw new InvalidOperationException($"Task not found: {t.TaskId}");
        }
        else if (mode == "upsert" && !string.IsNullOrWhiteSpace(t.TaskId))
        {
            entity = _db.Tasks.FirstOrDefault(x => x.TaskId == t.TaskId)
                     ?? new TaskItem { TaskId = t.TaskId! };
        }
        else
        {
            entity = new TaskItem { TaskId = _idService.NextTaskId() };
        }

        // Apply
        entity.ProjectId = projectId;
        entity.ParentTaskId = parentTaskId;
        entity.Title = t.Title;
        entity.Priority = taskPriority;
        
        if (taskStatus.HasValue)
            entity.Status = taskStatus.Value;
        
        // If status is still default for new entity, ensure it's ToDo (default)
        
        entity.Notes = t.Notes ?? entity.Notes ?? "";
        entity.Remark = t.Remark ?? entity.Remark ?? "";
        entity.Assignee = t.Assignee ?? entity.Assignee ?? "Chinmay";
        entity.DueDate = due;
        entity.Tags = t.Tags ?? entity.Tags ?? "";
        entity.GitBranch = t.GitBranch;
        entity.GitCommit = t.GitCommit;

        if (entity.SortOrder <= 0) entity.SortOrder = sort++;
        if (entity.CreatedAt == default) entity.CreatedAt = now;
        entity.UpdatedAt = now;

        if (_db.Entry(entity).State == EntityState.Detached)
        {
            _db.Tasks.Add(entity);
            created++;
        }
        else
        {
            updated++;
        }

        if (t.Subtasks != null && t.Subtasks.Count > 0)
        {
            foreach (var st in t.Subtasks)
            {
                ImportTaskRecursive(projectId, entity.TaskId, st, mode, ref sort, ref created, ref updated, now);
            }
        }
    }

    private static ProjectPlanImportResult Fail(string msg) => new() { Success = false, Message = msg };
}
