using CRAON.ProjectCommander.Core.Contracts.Import;

namespace CRAON.ProjectCommander.Core.Interfaces;

public interface IProjectPlanImportService
{
    Task<ProjectPlanImportResult> ImportAsync(string json);
    Task<ProjectPlanImportResult> ImportPlanModelAsync(ProjectPlanImportV1 plan);
    Task<ProjectPlanBatchImportResult> ImportBatchAsync(string jsonLines);
}

public sealed class ProjectPlanImportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public string? ProjectId { get; set; }
    public int TasksCreated { get; set; }
    public int TasksUpdated { get; set; }
}

public sealed class ProjectPlanBatchImportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public int ProjectsImported { get; set; }
    public int ProjectsFailed { get; set; }
    public int TotalTasksCreated { get; set; }
    public int TotalTasksUpdated { get; set; }
    public List<string> Errors { get; set; } = new();
}
