using CRAON.ProjectCommander.Core.Contracts;
using CRAON.ProjectCommander.Core.Models;

namespace CRAON.ProjectCommander.Services;

public static class NatActionApplier
{
    public static void Apply(TaskItem task, NatTaskRemarkV1 output)
    {
        foreach (var action in output.NextActions)
        {
            if (action.Type == "update_task_field" && action.Field == "remark")
            {
                task.Remark = action.Value;
            }
            // Add more action types as needed
        }
    }
}
