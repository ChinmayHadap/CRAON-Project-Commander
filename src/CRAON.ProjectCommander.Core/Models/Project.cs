namespace CRAON.ProjectCommander.Core.Models;

public class Project
{
    public string ProjectId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Client { get; set; } = "";
    public string Status { get; set; } = "Planned";  // Planned/In Progress/Paused/Done
    public string Priority { get; set; } = "P2";     // P1/P2/P3
    public string Description { get; set; } = "";
    public string CreatedAt { get; set; } = "";
    public string UpdatedAt { get; set; } = "";
}
