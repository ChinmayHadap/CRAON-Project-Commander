using System;

namespace CRAON.ProjectCommander.Core.Models;

public class NatRun
{
    public int NatRunId { get; set; }
    public string EntityType { get; set; } = "";  // task/project/report
    public string EntityId { get; set; } = "";
    public string RequestJson { get; set; } = "";
    public string ResponseJson { get; set; } = "";
    public string Schema { get; set; } = "";       // e.g., craon.task_remark.v1
    public double Confidence { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
