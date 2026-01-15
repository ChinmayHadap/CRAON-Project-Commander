using System.Text.RegularExpressions;

namespace CRAON.ProjectCommander.Services.Utilities;

public static class CommitMessageParser
{
    // Supports task IDs of any length (TC-0001 through TC-999999+)
    private static readonly Regex TaskIdPattern = new(@"TC-\d+", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static List<string> ExtractTaskIds(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return new List<string>();

        var matches = TaskIdPattern.Matches(message);
        return matches.Select(m => m.Value.ToUpper()).Distinct().ToList();
    }

    public static bool IsClosingCommit(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return false;

        return message.Contains("Closes", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("Fixes", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("Resolves", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("Completed", StringComparison.OrdinalIgnoreCase);
    }
}
