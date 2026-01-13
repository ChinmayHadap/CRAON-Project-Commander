using CRAON.ProjectCommander.Data;
using Microsoft.EntityFrameworkCore;

namespace CRAON.ProjectCommander.Services;

public static class IdGenerators
{
    private static readonly object _projectLock = new();
    private static readonly object _taskLock = new();
    private static int? _projectCounter = null;
    private static int? _taskCounter = null;

    public static string NextProjectId(AppDbContext db)
    {
        lock (_projectLock)
        {
            // Initialize counter from database on first call
            if (_projectCounter == null)
            {
                var max = db.Projects
                    .Select(p => p.ProjectId)
                    .AsEnumerable()
                    .Select(id => TryParseSuffix(id, "PR-"))
                    .DefaultIfEmpty(0)
                    .Max();
                _projectCounter = max;
            }

            _projectCounter++;
            return $"PR-{_projectCounter:D4}";
        }
    }

    public static string NextTaskId(AppDbContext db)
    {
        lock (_taskLock)
        {
            // Initialize counter from database on first call
            if (_taskCounter == null)
            {
                var max = db.Tasks
                    .Select(t => t.TaskId)
                    .AsEnumerable()
                    .Select(id => TryParseSuffix(id, "TC-"))
                    .DefaultIfEmpty(0)
                    .Max();
                _taskCounter = max;
            }

            _taskCounter++;
            return $"TC-{_taskCounter:D4}";
        }
    }

    private static int TryParseSuffix(string? id, string prefix)
    {
        if (string.IsNullOrWhiteSpace(id)) return 0;
        if (!id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return 0;
        var s = id.Substring(prefix.Length);
        return int.TryParse(s, out var n) ? n : 0;
    }
}
