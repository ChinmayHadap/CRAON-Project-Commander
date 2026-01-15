using System;
using CRAON.ProjectCommander.Core.Enums;

namespace CRAON.ProjectCommander.Core.Models;

public class TaskItem
{
    public string TaskId { get; set; } = "";
    public string ProjectId { get; set; } = "";
    public string? ParentTaskId { get; set; }

    public string Title { get; set; } = "";
    public ProjectTaskStatus Status { get; set; } = ProjectTaskStatus.ToDo;
    public Priority Priority { get; set; } = Priority.P2;

    public string Notes { get; set; } = "";
    public string Remark { get; set; } = "";

    public string Assignee { get; set; } = "Chinmay";
    public DateTime? DueDate { get; set; }

    public string Tags { get; set; } = "";
    public int SortOrder { get; set; }

    public string? GitBranch { get; set; }
    public string? GitCommit { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
