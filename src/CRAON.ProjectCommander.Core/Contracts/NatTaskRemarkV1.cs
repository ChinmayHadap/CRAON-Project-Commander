using System.Text.Json.Serialization;

namespace CRAON.ProjectCommander.Core.Contracts;

public class NatNextAction
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";
    
    [JsonPropertyName("field")]
    public string Field { get; set; } = "";
    
    [JsonPropertyName("value")]
    public string Value { get; set; } = "";
}

public class NatTaskRemarkV1
{
    [JsonPropertyName("schema")]
    public string Schema { get; set; } = "";
    
    [JsonPropertyName("task_id")]
    public string TaskId { get; set; } = "";
    
    [JsonPropertyName("remark")]
    public string Remark { get; set; } = "";
    
    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }
    
    [JsonPropertyName("next_actions")]
    public List<NatNextAction> NextActions { get; set; } = new();
}
