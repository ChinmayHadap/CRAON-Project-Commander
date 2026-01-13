# CRAON Project Commander — WPF Implementation Spec v1 (Offline-First + NAT Sidecar)

**Date:** 2026-01-09  
**Target OS:** Windows 11  
**UI:** WPF (.NET 8)  
**Storage:** SQLite (offline-first)  
**Automation (optional):** NeMo Agent Toolkit (NAT) as a local sidecar service on `http://localhost:8000`  
**Coding agent:** Antigravity (Git discipline with Task IDs)

---

## 1) What we’re building

**CRAON Project Commander** is a desktop project/task manager for CRAON projects:

- Projects → Epics/Modules → Tasks → Subtasks
- Offline-first, fast, local SQLite storage
- “Run NAT” to auto-generate structured fields like **Remark**, **Next actions**, prioritization, summaries
- Designed so the app still works **even if NAT is not running**

---

## 2) Recommended tech stack

- **WPF (.NET 8)** + **MVVM** pattern
- **SQLite** local database
- **EF Core SQLite** (recommended) or Dapper (optional later)
- `HttpClient` for NAT calls
- JSON: `System.Text.Json`

---

## 3) High-level architecture

### 3.1 Components

1) **WPF App (offline-first)**
- Stores all data in SQLite
- UI for CRUD, Kanban, filters, import/export

2) **NAT sidecar (optional)**
- Runs separately via:
  - `nat serve --config_file ...`
- Exposes `POST /generate`
- Returns structured JSON like:
  - `remark`
  - `confidence`
  - `next_actions[]` telling the app what to update

3) **Antigravity workflow discipline**
- Every task has an ID (e.g., `TC-0102`)
- Git branches/commits reference task IDs

---

## 4) Database schema (SQLite)

> **Note:** use ISO timestamps (`DateTime.UtcNow.ToString("o")`) for consistency.

### 4.1 `id_sequences`
Tracks incremental numbers to generate stable IDs offline.

| column | type | notes |
|---|---|---|
| key | TEXT PK | `PROJECT`, `TASK`, `SUBTASK`, `ACTIVITY` |
| next_value | INTEGER | next integer to allocate |

---

### 4.2 `projects`

| column | type |
|---|---|
| project_id | TEXT PK (e.g., `PR-0001`) |
| name | TEXT |
| client | TEXT |
| status | TEXT (`Planned/In Progress/Paused/Done`) |
| priority | TEXT (`P1/P2/P3`) |
| description | TEXT |
| created_at | TEXT (ISO) |
| updated_at | TEXT (ISO) |

---

### 4.3 `tasks`

| column | type | notes |
|---|---|---|
| task_id | TEXT PK (`TC-0102`) | app generates |
| project_id | TEXT FK | |
| parent_task_id | TEXT NULL | if this is a subtask, store parent here |
| title | TEXT | |
| status | TEXT | `To Do/In Progress/Blocked/Done` |
| priority | TEXT | `P1/P2/P3` |
| notes | TEXT | |
| remark | TEXT | (filled by NAT) |
| assignee | TEXT | default `Chinmay` |
| due_date | TEXT NULL | ISO date |
| tags | TEXT | comma-separated OR JSON string |
| sort_order | INTEGER | backlog ordering |
| git_branch | TEXT NULL | `feature/TC-0102-...` |
| git_commit | TEXT NULL | last commit id |
| created_at | TEXT | |
| updated_at | TEXT | |

---

### 4.4 `task_activity`

| column | type |
|---|---|
| activity_id | TEXT PK (`AC-000123`) |
| task_id | TEXT FK |
| event_type | TEXT (`CREATE/UPDATE/STATUS_CHANGE/NAT_APPLY/IMPORT`) |
| old_value | TEXT |
| new_value | TEXT |
| created_at | TEXT |

---

### 4.5 `nat_runs`

| column | type |
|---|---|
| nat_run_id | INTEGER PK |
| entity_type | TEXT (`task/project/report`) |
| entity_id | TEXT |
| request_json | TEXT |
| response_json | TEXT |
| schema | TEXT (e.g., `craon.task_remark.v1`) |
| confidence | REAL |
| created_at | TEXT |

---

### 4.6 `settings`

| key | value |
|---|---|
| `nat.enabled` | `true/false` |
| `nat.base_url` | `http://localhost:8000` |
| `nat.auto_fill_remark` | `true/false` |

---

## 5) Internal “APIs” (C# services)

### 5.1 `IIdService`
- `string NextProjectId()` → `PR-0001`
- `string NextTaskId()` → `TC-0102`
- `string NextActivityId()` → `AC-000123`

### 5.2 `ITaskService`
- `CreateTask(...)`
- `UpdateTask(taskId, patch)`
- `ListTasks(projectId, filters)`
- `MoveTask(taskId, newStatus, newOrder)`

### 5.3 `INatClient`
- `Task<NatEnvelope<T>> GenerateAsync<T>(string text)`
- `Task<bool> IsAvailableAsync()`

### 5.4 `IWorkflowService`
- `ImportPlan(projectPlanJson)`
- `FillRemark(taskId)`
- `GenerateWeeklyReport(projectId, range)`

---

## 6) NAT integration contract

### Request
`POST http://localhost:8000/generate`

```json
{ "text": "<string>" }
```

You can send either:
- plain text (“hello”), or
- **JSON string** for structured inputs (recommended)

### Response (example)
```json
{
  "value": {
    "schema": "craon.task_remark.v1",
    "task_id": "TC-102",
    "remark": "P1 [In Progress] ...",
    "confidence": 1.0,
    "next_actions": [
      { "type": "update_task_field", "field": "remark", "value": "..." }
    ]
  }
}
```

---

## 7) First 3 workflows (MVP)

### Workflow 1 — Create Task → Auto-ID → Fill Remark (optional)
1) User creates task in UI
2) App generates ID `TC-xxxx` and stores in SQLite
3) If `settings.nat.auto_fill_remark = true`:
   - App sends task JSON to NAT
   - Applies `next_actions` (updates remark)
4) Log activity `NAT_APPLY`

---

### Workflow 2 — Import Project Plan (paste JSON) → Create tasks/subtasks → Batch Remark
1) User opens “Import Plan”
2) Paste plan JSON (from ChatGPT or your notes)
3) App creates Project + tasks + subtasks
4) Optional “Run NAT for all tasks” batch run

---

### Workflow 3 — Weekly Status Report
1) App builds a snapshot (counts, blocked, P1 open tasks)
2) If NAT enabled:
   - NAT generates summary + next week plan JSON
3) Save report JSON; show in UI; export later

---

## 8) JSON contracts (stable schemas)

### 8.1 Task input to NAT — `craon.task.v1`
```json
{
  "schema": "craon.task.v1",
  "task_id": "TC-102",
  "title": "Implement GSTR-1 B2CS export",
  "status": "In Progress",
  "priority": "P1",
  "notes": "Need SP + UI button",
  "assignee": "Chinmay",
  "module": "GSTR-1"
}
```

### 8.2 NAT output for remark — `craon.task_remark.v1`
```json
{
  "schema": "craon.task_remark.v1",
  "task_id": "TC-102",
  "remark": "P1 [In Progress] Implement GSTR-1 B2CS export\nOwner: Chinmay | Notes: Need SP + UI button",
  "confidence": 1.0,
  "next_actions": [
    { "type": "update_task_field", "field": "remark", "value": "..." }
  ]
}
```

### 8.3 Import plan JSON — `craon.project_plan.v1`
> IDs are optional: **the app generates IDs**.

```json
{
  "schema": "craon.project_plan.v1",
  "project": { "name": "CRAON Project Commander", "priority": "P1" },
  "tasks": [
    {
      "title": "Create SQLite schema + migrations",
      "priority": "P1",
      "subtasks": [
        { "title": "Create tables (projects, tasks, activity)" },
        { "title": "ID generator sequences" }
      ]
    }
  ]
}
```

### 8.4 Weekly report output — `craon.weekly_report.v1`
```json
{
  "schema": "craon.weekly_report.v1",
  "project_id": "PR-0001",
  "summary": "This week we completed...",
  "risks": ["..."],
  "next_week": ["..."]
}
```

---

## 9) Antigravity + Git discipline

Rules:
- Branch: `feature/TC-0102-short-title`
- Commit: `TC-0102: implement NAT client + retry`
- PR title: `TC-0102 - NAT integration`

Store `git_branch` and `git_commit` in the task row for traceability.

---

# 10) Exact WPF solution skeleton structure (MVVM + EF Core + NAT client)

## 10.1 Solution layout

**Solution name:** `CRAON.ProjectCommander.sln`

Projects:
1) `CRAON.ProjectCommander.App` (WPF UI)
2) `CRAON.ProjectCommander.Core` (models + interfaces + DTOs)
3) `CRAON.ProjectCommander.Data` (EF Core SQLite DbContext + migrations + repositories)
4) `CRAON.ProjectCommander.Services` (domain services: ID, tasks, workflows, NAT client)

### Folder tree (recommended)

```text
CRAON.ProjectCommander/
├─ CRAON.ProjectCommander.sln
├─ src/
│  ├─ CRAON.ProjectCommander.App/
│  │  ├─ App.xaml
│  │  ├─ App.xaml.cs
│  │  ├─ MainWindow.xaml
│  │  ├─ MainWindow.xaml.cs
│  │  ├─ Views/
│  │  │  ├─ ProjectsView.xaml
│  │  │  ├─ TasksGridView.xaml
│  │  │  ├─ KanbanView.xaml
│  │  │  ├─ TaskEditorView.xaml
│  │  │  ├─ ImportPlanView.xaml
│  │  │  ├─ SettingsView.xaml
│  │  ├─ ViewModels/
│  │  │  ├─ MainViewModel.cs
│  │  │  ├─ ProjectsViewModel.cs
│  │  │  ├─ TasksGridViewModel.cs
│  │  │  ├─ KanbanViewModel.cs
│  │  │  ├─ TaskEditorViewModel.cs
│  │  │  ├─ ImportPlanViewModel.cs
│  │  │  ├─ SettingsViewModel.cs
│  │  ├─ Commands/
│  │  │  ├─ RelayCommand.cs
│  │  │  ├─ AsyncRelayCommand.cs
│  │  ├─ Resources/
│  │  │  ├─ Themes.xaml
│  │  ├─ Bootstrapper/
│  │  │  ├─ ServiceRegistration.cs
│  │
│  ├─ CRAON.ProjectCommander.Core/
│  │  ├─ Models/
│  │  │  ├─ Project.cs
│  │  │  ├─ TaskItem.cs
│  │  │  ├─ TaskActivity.cs
│  │  │  ├─ NatRun.cs
│  │  │  ├─ Setting.cs
│  │  │  ├─ IdSequence.cs
│  │  ├─ Contracts/
│  │  │  ├─ NatEnvelope.cs
│  │  │  ├─ NatTaskRemarkV1.cs
│  │  │  ├─ ProjectPlanV1.cs
│  │  ├─ Interfaces/
│  │  │  ├─ IIdService.cs
│  │  │  ├─ ITaskService.cs
│  │  │  ├─ INatClient.cs
│  │  │  ├─ IWorkflowService.cs
│  │
│  ├─ CRAON.ProjectCommander.Data/
│  │  ├─ AppDbContext.cs
│  │  ├─ Migrations/   (EF Core migrations)
│  │  ├─ Repositories/
│  │  │  ├─ TaskRepository.cs
│  │  │  ├─ ProjectRepository.cs
│  │  │  ├─ SettingsRepository.cs
│  │  ├─ DbInitializer.cs
│  │
│  ├─ CRAON.ProjectCommander.Services/
│  │  ├─ IdService.cs
│  │  ├─ TaskService.cs
│  │  ├─ WorkflowService.cs
│  │  ├─ NatClient.cs
│  │  ├─ NatActionApplier.cs
│  │  ├─ TimeProvider.cs
│
└─ docs/
   └─ (future: readme, screenshots, etc.)
```

---

## 10.2 Create the solution (commands)

> Run in PowerShell (Developer shell recommended):

```powershell
mkdir CRAON.ProjectCommander
cd CRAON.ProjectCommander

dotnet new sln -n CRAON.ProjectCommander

mkdir src
cd src

dotnet new wpf -n CRAON.ProjectCommander.App
dotnet new classlib -n CRAON.ProjectCommander.Core
dotnet new classlib -n CRAON.ProjectCommander.Data
dotnet new classlib -n CRAON.ProjectCommander.Services

cd ..
dotnet sln add .\src\CRAON.ProjectCommander.App\CRAON.ProjectCommander.App.csproj
dotnet sln add .\src\CRAON.ProjectCommander.Core\CRAON.ProjectCommander.Core.csproj
dotnet sln add .\src\CRAON.ProjectCommander.Data\CRAON.ProjectCommander.Data.csproj
dotnet sln add .\src\CRAON.ProjectCommander.Services\CRAON.ProjectCommander.Services.csproj
```

Add project references:

```powershell
dotnet add .\src\CRAON.ProjectCommander.App\CRAON.ProjectCommander.App.csproj reference .\src\CRAON.ProjectCommander.Core\CRAON.ProjectCommander.Core.csproj
dotnet add .\src\CRAON.ProjectCommander.App\CRAON.ProjectCommander.App.csproj reference .\src\CRAON.ProjectCommander.Services\CRAON.ProjectCommander.Services.csproj

dotnet add .\src\CRAON.ProjectCommander.Services\CRAON.ProjectCommander.Services.csproj reference .\src\CRAON.ProjectCommander.Core\CRAON.ProjectCommander.Core.csproj
dotnet add .\src\CRAON.ProjectCommander.Services\CRAON.ProjectCommander.Services.csproj reference .\src\CRAON.ProjectCommander.Data\CRAON.ProjectCommander.Data.csproj

dotnet add .\src\CRAON.ProjectCommander.Data\CRAON.ProjectCommander.Data.csproj reference .\src\CRAON.ProjectCommander.Core\CRAON.ProjectCommander.Core.csproj
```

---

## 10.3 NuGet packages

### For `CRAON.ProjectCommander.Data`
```powershell
dotnet add .\src\CRAON.ProjectCommander.Data\CRAON.ProjectCommander.Data.csproj package Microsoft.EntityFrameworkCore --version 8.*
dotnet add .\src\CRAON.ProjectCommander.Data\CRAON.ProjectCommander.Data.csproj package Microsoft.EntityFrameworkCore.Sqlite --version 8.*
dotnet add .\src\CRAON.ProjectCommander.Data\CRAON.ProjectCommander.Data.csproj package Microsoft.EntityFrameworkCore.Design --version 8.*
```

### For `CRAON.ProjectCommander.Services`
```powershell
dotnet add .\src\CRAON.ProjectCommander.Services\CRAON.ProjectCommander.Services.csproj package Microsoft.Extensions.Http --version 8.*
```

*(App project can remain lean; Services/Data hold the heavy dependencies.)*

---

## 10.4 Core models (minimal)

### `Core/Models/TaskItem.cs`
```csharp
namespace CRAON.ProjectCommander.Core.Models;

public class TaskItem
{
    public string TaskId { get; set; } = "";
    public string ProjectId { get; set; } = "";
    public string? ParentTaskId { get; set; }

    public string Title { get; set; } = "";
    public string Status { get; set; } = "To Do";     // To Do/In Progress/Blocked/Done
    public string Priority { get; set; } = "P2";      // P1/P2/P3

    public string Notes { get; set; } = "";
    public string Remark { get; set; } = "";

    public string Assignee { get; set; } = "Chinmay";
    public string? DueDate { get; set; }              // ISO date string

    public string Tags { get; set; } = "";
    public int SortOrder { get; set; }

    public string? GitBranch { get; set; }
    public string? GitCommit { get; set; }

    public string CreatedAt { get; set; } = "";
    public string UpdatedAt { get; set; } = "";
}
```

---

## 10.5 EF Core DbContext skeleton

### `Data/AppDbContext.cs`
```csharp
using Microsoft.EntityFrameworkCore;
using CRAON.ProjectCommander.Core.Models;

namespace CRAON.ProjectCommander.Data;

public class AppDbContext : DbContext
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<TaskActivity> TaskActivities => Set<TaskActivity>();
    public DbSet<NatRun> NatRuns => Set<NatRun>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<IdSequence> IdSequences => Set<IdSequence>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>().HasKey(x => x.ProjectId);
        modelBuilder.Entity<TaskItem>().HasKey(x => x.TaskId);
        modelBuilder.Entity<TaskActivity>().HasKey(x => x.ActivityId);
        modelBuilder.Entity<Setting>().HasKey(x => x.Key);
        modelBuilder.Entity<IdSequence>().HasKey(x => x.Key);

        modelBuilder.Entity<TaskItem>()
            .HasIndex(x => new { x.ProjectId, x.SortOrder });

        base.OnModelCreating(modelBuilder);
    }
}
```

---

## 10.6 NAT client (sidecar HTTP)

### `Core/Contracts/NatEnvelope.cs`
```csharp
namespace CRAON.ProjectCommander.Core.Contracts;

public class NatEnvelope<T>
{
    public T? Value { get; set; }
}
```

### `Core/Contracts/NatTaskRemarkV1.cs`
```csharp
namespace CRAON.ProjectCommander.Core.Contracts;

public class NatNextAction
{
    public string Type { get; set; } = "";
    public string Field { get; set; } = "";
    public string Value { get; set; } = "";
}

public class NatTaskRemarkV1
{
    public string Schema { get; set; } = "";
    public string Task_Id { get; set; } = ""; // map with JsonPropertyName later if needed
    public string Remark { get; set; } = "";
    public double Confidence { get; set; }
    public List<NatNextAction> Next_Actions { get; set; } = new();
}
```

> In practice, use `[JsonPropertyName("task_id")]` etc. This skeleton keeps it simple; you’ll add attributes during implementation.

### `Services/NatClient.cs`
```csharp
using System.Net.Http.Json;
using System.Text.Json;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Contracts;

namespace CRAON.ProjectCommander.Services;

public class NatClient : INatClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _json;

    public NatClient(HttpClient http)
    {
        _http = http;
        _json = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public async Task<NatEnvelope<T>> GenerateAsync<T>(string text, CancellationToken ct = default)
    {
        var payload = new { text };
        using var resp = await _http.PostAsJsonAsync("/generate", payload, _json, ct);
        resp.EnsureSuccessStatusCode();

        var envelope = await resp.Content.ReadFromJsonAsync<NatEnvelope<T>>(_json, ct);
        return envelope ?? new NatEnvelope<T>();
    }

    public async Task<bool> IsAvailableAsync(CancellationToken ct = default)
    {
        try
        {
            var env = await GenerateAsync<object>("ping", ct);
            return env != null;
        }
        catch
        {
            return false;
        }
    }
}
```

---

## 10.7 Applying `next_actions` (important)

### `Services/NatActionApplier.cs`
```csharp
using CRAON.ProjectCommander.Core.Contracts;
using CRAON.ProjectCommander.Core.Models;

namespace CRAON.ProjectCommander.Services;

public static class NatActionApplier
{
    public static void Apply(TaskItem task, NatTaskRemarkV1 output)
    {
        foreach (var act in output.Next_Actions)
        {
            if (act.Type == "update_task_field" && act.Field == "remark")
            {
                task.Remark = act.Value;
            }
        }
    }
}
```

---

## 10.8 Dependency injection registration (WPF)

### `App/Bootstrapper/ServiceRegistration.cs`
```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using CRAON.ProjectCommander.Data;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Services;

namespace CRAON.ProjectCommander.App.Bootstrapper;

public static class ServiceRegistration
{
    public static ServiceProvider Build()
    {
        var services = new ServiceCollection();

        var dbPath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CRAON.ProjectCommander",
            "projectcommander.db"
        );

        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

        services.AddDbContext<AppDbContext>(opt =>
            opt.UseSqlite($"Data Source={dbPath}")
        );

        services.AddHttpClient<INatClient, NatClient>(client =>
        {
            client.BaseAddress = new Uri("http://localhost:8000");
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        // TODO:
        // services.AddScoped<IIdService, IdService>();
        // services.AddScoped<ITaskService, TaskService>();
        // services.AddScoped<IWorkflowService, WorkflowService>();

        return services.BuildServiceProvider();
    }
}
```

### Hook into `App.xaml.cs`
```csharp
public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = default!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Services = CRAON.ProjectCommander.App.Bootstrapper.ServiceRegistration.Build();

        var main = new MainWindow();
        main.Show();
    }
}
```

---

## 10.9 First screen set (MVP)
- **ProjectsView**: list + create project
- **TasksGridView**: grid with filters (Project, Status, Priority)
- **TaskEditorView**: edit notes, remark, due date, assignee
- **ImportPlanView**: paste JSON plan, import
- **SettingsView**: NAT enabled, base URL, auto-fill remark

---

# 11) Testing NAT integration (your proven task call)

### Start NAT sidecar
```powershell
nat serve --config_file C:\CRAON\nat-workflows\craon_import_plan2\configs\config.yml
```

### Test call (PowerShell)
```powershell
$task = @{
  task_id  = "TC-102"
  title    = "Implement GSTR-1 B2CS export"
  status   = "In Progress"
  priority = "P1"
  notes    = "Need SP + UI button"
  assignee = "Chinmay"
} | ConvertTo-Json -Compress

$body = @{ text = $task } | ConvertTo-Json -Compress

Invoke-RestMethod -Method Post `
  -Uri "http://localhost:8000/generate" `
  -ContentType "application/json" `
  -Body $body | ConvertTo-Json -Depth 10
```

---

# 12) What to build first (execution order)

1) Create solution structure + references (Section 10.2)
2) Implement Core models + DbContext
3) Add migrations + initialize DB + seed `id_sequences`
4) Create Projects screen + CRUD
5) Create Task grid screen + CRUD
6) Add NAT “Fill Remark” button:
   - build `craon.task.v1` JSON
   - call NAT
   - apply `next_actions`
   - log activity + nat_run
7) Add Import Plan screen (paste JSON)

---

## Appendix A — Minimum IDs formatting
- Project: `PR-{0000}`
- Task: `TC-{0000}`
- Activity: `AC-{000000}`

---

## Appendix B — Offline-first rules
- App must work without NAT running
- NAT must be optional and controlled by Settings
- NAT calls must timeout safely and show friendly UI errors

---

**End of Spec v1**
