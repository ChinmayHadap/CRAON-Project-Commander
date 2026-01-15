using System.Text.Json.Serialization;

namespace CRAON.ProjectCommander.Core.Contracts;

public class ProjectPlanTask
{
    [JsonPropertyName("taskId")]
    public string? TaskId { get; set; }  // NEW: For updates
    
    [JsonPropertyName("title")]
    public string Title { get; set; } = "";
    
    [JsonPropertyName("priority")]
    public string Priority { get; set; } = "P2";

    [JsonPropertyName("status")]
    public string? Status { get; set; }
    
    [JsonPropertyName("subtasks")]
    public List<ProjectPlanTask> Subtasks { get; set; } = new();
}

public class ProjectPlanProject
{
    [JsonPropertyName("projectId")]
    public string? ProjectId { get; set; }  // NEW: For updates
    
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
    
    [JsonPropertyName("priority")]
    public string Priority { get; set; } = "P2";
    
    [JsonPropertyName("client")]
    public string Client { get; set; } = "";

    [JsonPropertyName("status")]
    public string? Status { get; set; }
}

public class ProjectPlanV1
{
    [JsonPropertyName("schema")]
    public string Schema { get; set; } = "craon.project_plan.v1";
    
    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "create";  // NEW: create/update/upsert
    
    [JsonPropertyName("project")]
    public ProjectPlanProject Project { get; set; } = new();
    
    [JsonPropertyName("tasks")]
    public List<ProjectPlanTask> Tasks { get; set; } = new();
}
