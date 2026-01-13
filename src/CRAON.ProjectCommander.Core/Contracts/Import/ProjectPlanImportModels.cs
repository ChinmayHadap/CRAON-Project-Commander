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
