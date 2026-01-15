using System.ComponentModel;

namespace CRAON.ProjectCommander.Core.Enums;

public enum ProjectTaskStatus
{
    [Description("To Do")]
    ToDo,
    
    [Description("In Progress")]
    InProgress,
    
    [Description("Blocked")]
    Blocked,
    
    [Description("Done")]
    Done
}
