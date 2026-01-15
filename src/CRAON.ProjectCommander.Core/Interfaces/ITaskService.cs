using CRAON.ProjectCommander.Core.Enums;
using CRAON.ProjectCommander.Core.Models;

namespace CRAON.ProjectCommander.Core.Interfaces;

public interface ITaskService
{
    Task<TaskItem> CreateTaskAsync(TaskItem task);
    Task<TaskItem?> GetTaskAsync(string taskId);
    Task<List<TaskItem>> ListTasksAsync(string? projectId = null, ProjectTaskStatus? status = null, Priority? priority = null);
    Task UpdateTaskAsync(TaskItem task);
    Task DeleteTaskAsync(string taskId);
    Task MoveTaskAsync(string taskId, ProjectTaskStatus newStatus, int newSortOrder);
}
