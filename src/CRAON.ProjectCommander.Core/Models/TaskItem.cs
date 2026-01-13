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
