using System;
using CRAON.ProjectCommander.Core.Enums;

namespace CRAON.ProjectCommander.Core.Models;

public class Project
{
    public string ProjectId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Client { get; set; } = "";
    public ProjectStatus Status { get; set; } = ProjectStatus.Planned;
    public Priority Priority { get; set; } = Priority.P2;
    public string Description { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
