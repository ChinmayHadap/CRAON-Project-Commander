# CRAON Project Commander — Import Plan vNext (Schema + Code Skeleton)

This document upgrades your **Import Plan** pipeline so it can import **Status/Description/Notes/Assignee/DueDate/Tags/Remark/Git refs**, while remaining compatible with your existing `craon.project_plan.v1` JSON (old files still work).

---

## 1) Goals

After this change, Import Plan will support:

### Project fields (importable)
- `name` ✅ (existing)
- `client` ✅ (existing)
- `priority` ✅ (existing)
- `status` ✅ (NEW)
- `description` ✅ (NEW)

### Task fields (importable)
- `title` ✅ (existing)
- `priority` ✅ (existing)
- `status` ✅ (NEW)
- `notes` ✅ (NEW)
- `remark` ✅ (NEW)
- `assignee` ✅ (NEW)
- `dueDate` ✅ (NEW)
- `tags` ✅ (NEW)
- `gitBranch` ✅ (NEW)
- `gitCommit` ✅ (NEW)

---

## 2) JSON Contract (Extended but still `craon.project_plan.v1`)

### Allowed enums (case-sensitive)

**Project.priority:** `P1|P2|P3|P4`  
**Project.status:** `Planned|Active|On Hold|Completed|Cancelled`

**Task.priority:** `P1|P2|P3|P4`  
**Task.status:** `To Do|In Progress|Blocked|Done`

### CREATE (mode=`create`)
```json
{
  "schema": "craon.project_plan.v1",
  "mode": "create",
  "project": {
    "name": "CRAON Project Commander",
    "client": "CRAON (Internal)",
    "priority": "P1",
    "status": "Completed",
    "description": "WPF desktop app: Projects + Tasks + Import Plan + NAT remark generator + Settings."
  },
  "tasks": [
    {
      "title": "Finalize solution skeleton and architecture",
      "priority": "P1",
      "status": "Done",
      "notes": "Confirm projects/tasks models, DI setup, navigation shell, EF Core db.",
      "assignee": "Chinmay",
      "tags": "wpf,architecture,efcore",
      "subtasks": [
        {
          "title": "Confirm model fields mapping",
          "status": "Done",
          "notes": "Project: Name/Client/Priority/Status/Description; Task: Title/Status/Priority/Notes/Remark/Tags."
        }
      ]
    },
    {
      "title": "Add NAT Fill Remark integration",
      "priority": "P1",
      "status": "Done",
      "notes": "Button in Task Editor calls NAT /generate; applies remark; stores NatRun with confidence.",
      "tags": ["nat","ai","remark"],
      "gitBranch": "feature/nat-fill-remark"
    }
  ]
}
```

### UPDATE (mode=`update`) — IDs required
```json
{
  "schema": "craon.project_plan.v1",
  "mode": "update",
  "project": {
    "projectId": "PR-0001",
    "name": "CRAON Project Commander",
    "client": "CRAON (Internal)",
    "priority": "P1",
    "status": "Completed",
    "description": "Updated: NAT fill remark integrated + Import Plan extended fields."
  },
  "tasks": [
    {
      "taskId": "TC-0102",
      "title": "Implement GSTR-1 B2CS export",
      "priority": "P1",
      "status": "In Progress",
      "notes": "Need SP + UI button. Use NAT Fill Remark to generate remark once notes are filled.",
      "assignee": "Chinmay",
      "tags": "gst,sp,ui"
    }
  ]
}
```

### UPSERT (mode=`upsert`) — safe mixed usage
- If `projectId` exists → update, else create
- If `taskId` exists → update, else create

```json
{
  "schema": "craon.project_plan.v1",
  "mode": "upsert",
  "project": {
    "projectId": "PR-0001",
    "name": "CRAON Project Commander",
    "client": "CRAON (Internal)",
    "priority": "P1",
    "status": "Active"
  },
  "tasks": [
    {
      "taskId": "TC-0001",
      "title": "Harden importer validations",
      "priority": "P2",
      "status": "In Progress",
      "notes": "Enforce enum checks + length checks + dueDate parse."
    },
    {
      "title": "NEW: Batch import (multi-project) wrapper schema",
      "priority": "P3",
      "notes": "Optional enhancement: one JSON containing many project plans."
    }
  ]
}
```

---

## 3) Validation Rules (Recommended)

### Project
- `name` required, max 200
- `client` required, max 200
- `priority` must be `P1..P4`
- `status` (if provided) must be allowed enum
- `description` max 2000 (recommended)

### Task
- `title` required, max 500
- `priority` must be `P1..P4`
- `status` (if provided) must be allowed enum
- `notes` max 4000 (recommended)
- `remark` max 2000 (recommended)
- `assignee` max 100 (recommended)
- `dueDate` if provided must parse as ISO date (`yyyy-MM-dd` or ISO 8601)
- `tags` accept **either**:
  - comma string `"a,b,c"` OR
  - JSON array `["a","b"]`
  and store as comma string

---

## 4) C# DTOs (Contracts)

Create: `src/CRAON.ProjectCommander.Core/Contracts/Import/ProjectPlanImportModels.cs`

```csharp
using System.Text.Json.Serialization;

namespace CRAON.ProjectCommander.Core.Contracts.Import;

public sealed class ProjectPlanImportV1
{
    [JsonPropertyName("schema")]
    public string Schema { get; set; } = "craon.project_plan.v1";

    [JsonPropertyName("mode")]
    public string? Mode { get; set; } // create | update | upsert

    [JsonPropertyName("project")]
    public ProjectImportV1 Project { get; set; } = new();

    [JsonPropertyName("tasks")]
    public List<TaskImportV1> Tasks { get; set; } = new();
}

public sealed class ProjectImportV1
{
    [JsonPropertyName("projectId")]
    public string? ProjectId { get; set; } // required for update, optional for upsert/create

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("client")]
    public string Client { get; set; } = "";

    [JsonPropertyName("priority")]
    public string Priority { get; set; } = "P3";

    // NEW
    [JsonPropertyName("status")]
    public string? Status { get; set; } // Planned|Active|On Hold|Completed|Cancelled

    // NEW
    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

public sealed class TaskImportV1
{
    [JsonPropertyName("taskId")]
    public string? TaskId { get; set; } // required for update, optional for upsert/create

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("priority")]
    public string Priority { get; set; } = "P3";

    // NEW
    [JsonPropertyName("status")]
    public string? Status { get; set; } // To Do|In Progress|Blocked|Done

    // NEW
    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    // NEW
    [JsonPropertyName("remark")]
    public string? Remark { get; set; }

    // NEW
    [JsonPropertyName("assignee")]
    public string? Assignee { get; set; }

    // NEW
    [JsonPropertyName("dueDate")]
    public string? DueDate { get; set; } // ISO string

    // NEW (string or array supported by custom converter)
    [JsonPropertyName("tags")]
    [JsonConverter(typeof(TagsJsonConverter))]
    public string? Tags { get; set; } // stored as comma-separated

    // NEW
    [JsonPropertyName("gitBranch")]
    public string? GitBranch { get; set; }

    // NEW
    [JsonPropertyName("gitCommit")]
    public string? GitCommit { get; set; }

    [JsonPropertyName("subtasks")]
    public List<TaskImportV1>? Subtasks { get; set; }
}
```

### Tags converter
Create: `src/CRAON.ProjectCommander.Core/Contracts/Import/TagsJsonConverter.cs`

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CRAON.ProjectCommander.Core.Contracts.Import;

public sealed class TagsJsonConverter : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // Accept "a,b,c"
        if (reader.TokenType == JsonTokenType.String)
        {
            var s = reader.GetString();
            return Normalize(s);
        }

        // Accept ["a","b"]
        if (reader.TokenType == JsonTokenType.StartArray)
        {
            var tags = new List<string>();
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndArray) break;
                if (reader.TokenType == JsonTokenType.String)
                {
                    var t = reader.GetString();
                    if (!string.IsNullOrWhiteSpace(t)) tags.Add(t.Trim());
                }
            }
            return string.Join(", ", tags.Distinct(StringComparer.OrdinalIgnoreCase));
        }

        // Anything else -> null
        reader.Skip();
        return null;
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value);
    }

    private static string? Normalize(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var parts = s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(", ", parts.Distinct(StringComparer.OrdinalIgnoreCase));
    }
}
```

---

## 5) Import Service (Mapping + Validation)

Create: `src/CRAON.ProjectCommander.Core/Interfaces/IProjectPlanImportService.cs`

```csharp
using CRAON.ProjectCommander.Core.Contracts.Import;

namespace CRAON.ProjectCommander.Core.Interfaces;

public interface IProjectPlanImportService
{
    Task<ProjectPlanImportResult> ImportAsync(string json);
}

public sealed class ProjectPlanImportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public string? ProjectId { get; set; }
    public int TasksCreated { get; set; }
    public int TasksUpdated { get; set; }
}
```

Create: `src/CRAON.ProjectCommander.Core/Services/ProjectPlanImportService.cs`

```csharp
using System.Globalization;
using System.Text.Json;
using CRAON.ProjectCommander.Core.Contracts.Import;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Data;
using CRAON.ProjectCommander.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace CRAON.ProjectCommander.Core.Services;

public sealed class ProjectPlanImportService : IProjectPlanImportService
{
    private static readonly HashSet<string> ProjectPriorities = new(["P1","P2","P3","P4"]);
    private static readonly HashSet<string> TaskPriorities    = new(["P1","P2","P3","P4"]);

    private static readonly HashSet<string> ProjectStatuses = new(["Planned","Active","On Hold","Completed","Cancelled"]);
    private static readonly HashSet<string> TaskStatuses    = new(["To Do","In Progress","Blocked","Done"]);

    private readonly AppDbContext _db;

    public ProjectPlanImportService(AppDbContext db) => _db = db;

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
        if (p.Client.Length > 200) return Fail("Project.client max 200 chars.");
        if (!ProjectPriorities.Contains(p.Priority)) return Fail("Project.priority must be P1, P2, P3, or P4.");
        if (p.Status is not null && !ProjectStatuses.Contains(p.Status)) return Fail("Project.status is invalid.");

        // Load or create Project
        Project projectEntity;
        var now = DateTime.UtcNow.ToString("o");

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
            projectEntity = new Project { ProjectId = IdGenerators.NextProjectId(_db) };
        }

        // Apply project fields
        projectEntity.Name = p.Name;
        projectEntity.Client = p.Client;
        projectEntity.Priority = p.Priority;
        projectEntity.Status = p.Status ?? (projectEntity.Status ?? "Planned");
        projectEntity.Description = p.Description;

        if (string.IsNullOrWhiteSpace(projectEntity.CreatedAt)) projectEntity.CreatedAt = now;
        projectEntity.UpdatedAt = now;

        if (_db.Entry(projectEntity).State == EntityState.Detached) _db.Projects.Add(projectEntity);

        // Import tasks
        var created = 0;
        var updated = 0;
        var sort = 1;

        foreach (var t in plan.Tasks)
        {
            await ImportTaskRecursive(projectEntity.ProjectId, null, t, mode, ref sort, ref created, ref updated, now);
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

    private async Task ImportTaskRecursive(
        string projectId,
        string? parentTaskId,
        TaskImportV1 t,
        string mode,
        ref int sort,
        ref int created,
        ref int updated,
        string nowIso)
    {
        // Normalize
        t.Title = (t.Title ?? "").Trim();
        t.Priority = (t.Priority ?? "").Trim();
        t.Status = string.IsNullOrWhiteSpace(t.Status) ? null : t.Status.Trim();

        if (string.IsNullOrWhiteSpace(t.Title))
            throw new InvalidOperationException("Task.title is required.");
        if (t.Title.Length > 500)
            throw new InvalidOperationException("Task.title max 500 chars.");
        if (!TaskPriorities.Contains(t.Priority))
            throw new InvalidOperationException("Task.priority must be P1, P2, P3, or P4.");
        if (t.Status is not null && !TaskStatuses.Contains(t.Status))
            throw new InvalidOperationException("Task.status is invalid.");

        // Parse due date (optional)
        string? dueIso = null;
        if (!string.IsNullOrWhiteSpace(t.DueDate))
        {
            if (DateTime.TryParse(t.DueDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var due))
                dueIso = due.ToString("o");
            else
                throw new InvalidOperationException("Task.dueDate is not a valid date/ISO string.");
        }

        TaskItem entity;

        if (mode == "update")
        {
            if (string.IsNullOrWhiteSpace(t.TaskId))
                throw new InvalidOperationException("task.taskId is required for update mode.");

            entity = await _db.Tasks.FirstOrDefaultAsync(x => x.TaskId == t.TaskId);
            if (entity == null)
                throw new InvalidOperationException($"Task not found: {t.TaskId}");
        }
        else if (mode == "upsert" && !string.IsNullOrWhiteSpace(t.TaskId))
        {
            entity = await _db.Tasks.FirstOrDefaultAsync(x => x.TaskId == t.TaskId)
                     ?? new TaskItem { TaskId = t.TaskId! };
        }
        else
        {
            entity = new TaskItem { TaskId = IdGenerators.NextTaskId(_db) };
        }

        // Apply
        entity.ProjectId = projectId;
        entity.ParentTaskId = parentTaskId;
        entity.Title = t.Title;
        entity.Priority = t.Priority;
        entity.Status = t.Status ?? (entity.Status ?? "To Do");
        entity.Notes = t.Notes;
        entity.Remark = t.Remark;
        entity.Assignee = t.Assignee;
        entity.DueDate = dueIso;
        entity.Tags = t.Tags;
        entity.GitBranch = t.GitBranch;
        entity.GitCommit = t.GitCommit;

        if (entity.SortOrder <= 0) entity.SortOrder = sort++;
        if (string.IsNullOrWhiteSpace(entity.CreatedAt)) entity.CreatedAt = nowIso;
        entity.UpdatedAt = nowIso;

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
                await ImportTaskRecursive(projectId, entity.TaskId, st, mode, ref sort, ref created, ref updated, nowIso);
            }
        }
    }

    private static ProjectPlanImportResult Fail(string msg) => new() { Success = false, Message = msg };
}
```

### ID Generators (simple)
Create: `src/CRAON.ProjectCommander.Core/Services/IdGenerators.cs`

```csharp
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.Core.Services;

public static class IdGenerators
{
    public static string NextProjectId(AppDbContext db)
    {
        // PR-0001 style: get max numeric suffix
        var max = db.Projects
            .Select(p => p.ProjectId)
            .AsEnumerable()
            .Select(id => TryParseSuffix(id, "PR-"))
            .DefaultIfEmpty(0)
            .Max();

        return $"PR-{(max + 1):D4}";
    }

    public static string NextTaskId(AppDbContext db)
    {
        var max = db.Tasks
            .Select(t => t.TaskId)
            .AsEnumerable()
            .Select(id => TryParseSuffix(id, "TC-"))
            .DefaultIfEmpty(0)
            .Max();

        return $"TC-{(max + 1):D4}";
    }

    private static int TryParseSuffix(string? id, string prefix)
    {
        if (string.IsNullOrWhiteSpace(id)) return 0;
        if (!id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return 0;
        var s = id.Substring(prefix.Length);
        return int.TryParse(s, out var n) ? n : 0;
    }
}
```

> Note: This uses `AsEnumerable()` which pulls IDs into memory. For small local apps it's fine. If you want pure SQL, we can store numeric sequences in a table later.

---

## 6) Wire into WPF App (DI + ViewModel)

### Register service
In your DI composition root (where you add services):

```csharp
services.AddScoped<IProjectPlanImportService, ProjectPlanImportService>();
```

### Use it in Import Plan UI
Where you currently parse the JSON and create only title/priority tasks, replace with:

```csharp
var importer = scope.ServiceProvider.GetRequiredService<IProjectPlanImportService>();
var result = await importer.ImportAsync(jsonText);

if (!result.Success)
{
    MessageBox.Show(result.Message, "Import Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
    return;
}

MessageBox.Show(result.Message, "Import Success", MessageBoxButton.OK, MessageBoxImage.Information);
```

---

## 7) NAT Sidecar Starter Script (Windows)

### Option A: `.bat` (simple)
Create `tools\start_nat.bat`:

```bat
@echo off
setlocal

set NAT_VENV=C:\CRAON\nat-venv
set WORKFLOW_DIR=C:\CRAON\nat-workflows\craon_import_plan2
set CONFIG=%WORKFLOW_DIR%\configs\config.yml

call "%NAT_VENV%\Scripts\activate.bat"
cd /d "%WORKFLOW_DIR%"

echo Starting NAT server with config: %CONFIG%
nat serve --config_file "%CONFIG%"

endlocal
```

### Option B: `.ps1` (better logs)
Create `tools\start_nat.ps1`:

```powershell
$NAT_VENV = "C:\CRAON\nat-venv"
$WORKFLOW_DIR = "C:\CRAON\nat-workflows\craon_import_plan2"
$config = Join-Path $WORKFLOW_DIR "configs\config.yml"

& (Join-Path $NAT_VENV "Scripts\Activate.ps1")
Set-Location $WORKFLOW_DIR

Write-Host "Starting NAT using $config"
nat serve --config_file $config
```

---

## 8) Testing Checklist

### Importer
1) Import old v1 JSON (only name/client/priority + title/priority) → should still work  
2) Import extended JSON with:
   - project.status, project.description
   - task.status, notes, tags array, dueDate  
3) Confirm:
   - project shows correct status/description
   - tasks show notes/tags/due date
   - subtasks appear with ParentTaskId

### NAT Fill Remark
1) Start NAT (script above)
2) Open Task → add Title + Notes
3) Click 🤖 Fill → Remark populated + NatRun stored

---

## 9) One-time improvement (recommended)
To avoid “unknown fields ignored but not saved” confusion:
- Update your in-app “Import Plan Help” screen to list **all import-supported fields** after this change.
