using CRAON.ProjectCommander.Core.Contracts;

namespace CRAON.ProjectCommander.Core.Interfaces;

public interface IWorkflowService
{
    Task<string> ImportPlanAsync(ProjectPlanV1 plan);
    Task FillRemarkAsync(string taskId);
    Task<string> GenerateWeeklyReportAsync(string projectId, DateTime startDate, DateTime endDate);
}
