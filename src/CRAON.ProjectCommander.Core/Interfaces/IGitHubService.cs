namespace CRAON.ProjectCommander.Core.Interfaces;

public interface IGitHubService
{
    Task<(bool IsSuccess, string ErrorMessage)> TestConnectionAsync(string token, string owner, string repo);
    Task<List<GitHubCommitInfo>> FetchRecentCommitsAsync(DateTime since);
    Task SyncTaskStatusesAsync();
}

public class GitHubCommitInfo
{
    public string Sha { get; set; } = "";
    public string Message { get; set; } = "";
    public string Branch { get; set; } = "";
    public DateTime CommittedAt { get; set; }
    public string Author { get; set; } = "";
}
