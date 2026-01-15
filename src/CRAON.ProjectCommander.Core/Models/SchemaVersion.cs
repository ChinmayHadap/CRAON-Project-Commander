namespace CRAON.ProjectCommander.Core.Models;

/// <summary>
/// Tracks database schema versions for future migrations
/// </summary>
public class SchemaVersion
{
    public int Version { get; set; }
    public string AppliedAt { get; set; } = "";
    public string Description { get; set; } = "";
}
