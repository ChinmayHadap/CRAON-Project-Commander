using System;

namespace CRAON.ProjectCommander.Core.Models;

public class TaskActivity
{
    public string ActivityId { get; set; } = "";
    public string TaskId { get; set; } = "";
    public string EventType { get; set; } = "";  // CREATE/UPDATE/STATUS_CHANGE/NAT_APPLY/IMPORT
    public string OldValue { get; set; } = "";
    public string NewValue { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
