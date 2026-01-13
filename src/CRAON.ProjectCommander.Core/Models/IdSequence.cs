namespace CRAON.ProjectCommander.Core.Models;

public class IdSequence
{
    public string Key { get; set; } = "";      // PROJECT, TASK, SUBTASK, ACTIVITY
    public int NextValue { get; set; }
}
