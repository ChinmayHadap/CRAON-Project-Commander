using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Data;
using CRAON.ProjectCommander.Services.Utilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Octokit;

namespace CRAON.ProjectCommander.Services;

public class GitHubSyncService : IGitHubService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private GitHubClient? _client;

    public GitHubSyncService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<(bool IsSuccess, string ErrorMessage)> TestConnectionAsync(string token, string owner, string repo)
    {
        try
        {
            var client = CreateClient(token);
            var repository = await client.Repository.Get(owner, repo);
            return (true, "Connection successful!");
        }
        catch (Octokit.AuthorizationException)
        {
            return (false, "Authentication failed. Please check your Personal Access Token.");
        }
        catch (Octokit.NotFoundException)
        {
            return (false, $"Repository '{owner}/{repo}' not found. Check the Owner and Repository Name.");
        }
        catch (Exception ex)
        {
            return (false, $"Connection failed: {ex.Message}");
        }
    }

    public async Task<List<GitHubCommitInfo>> FetchRecentCommitsAsync(DateTime since)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var token = await GetSettingAsync(db, "github.token");
        var owner = await GetSettingAsync(db, "github.owner");
        var repo = await GetSettingAsync(db, "github.repo");

        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(repo))
            return new List<GitHubCommitInfo>();

        try
        {
            _client = CreateClient(token);
            var request = new CommitRequest { Since = since };
            var commits = await _client.Repository.Commit.GetAll(owner, repo, request);

            return commits.Select(c => new GitHubCommitInfo
            {
                Sha = c.Sha,
                Message = c.Commit.Message,
                Branch = "", 
                CommittedAt = c.Commit.Author.Date.DateTime,
                Author = c.Commit.Author.Name
            }).ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GitHub API Error: {ex.Message}");
            return new List<GitHubCommitInfo>();
        }
    }

    public async Task SyncTaskStatusesAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var enabledStr = await GetSettingAsync(db, "github.auto_sync");
        var enabled = bool.TryParse(enabledStr, out var result) && result;
        
        if (!enabled) return;

        var lastSyncStr = await GetSettingAsync(db, "github.last_sync");
        var lastSync = DateTime.TryParse(lastSyncStr, out var date) ? date : DateTime.UtcNow.AddDays(-7);
        
        var commits = await FetchRecentCommitsAsync(lastSync);

        foreach (var commit in commits)
        {
            var taskIds = CommitMessageParser.ExtractTaskIds(commit.Message);
            foreach (var taskId in taskIds)
            {
                await UpdateTaskStatus(db, taskId, commit);
            }
        }

        // Update last sync time
        await UpdateSettingAsync(db, "github.last_sync", DateTime.UtcNow.ToString("o"));
    }

    private async Task UpdateTaskStatus(AppDbContext db, string taskId, GitHubCommitInfo commit)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.TaskId == taskId);
        if (task == null) return;

        var isFirstCommit = string.IsNullOrEmpty(task.GitCommit);
        var isClosing = CommitMessageParser.IsClosingCommit(commit.Message);

        // Rule 1: First commit → In Progress
        if (isFirstCommit && task.Status == "To Do")
        {
            task.Status = "In Progress";
        }

        // Rule 2: Closing commit → Done
        if (isClosing)
        {
            task.Status = "Done";
        }

        // Update git fields
        task.GitCommit = commit.Sha;
        task.UpdatedAt = DateTime.UtcNow.ToString("o");

        await db.SaveChangesAsync();
    }

    private GitHubClient CreateClient(string token)
    {
        var client = new GitHubClient(new ProductHeaderValue("CRAON-ProjectCommander"));
        client.Credentials = new Credentials(token);
        return client;
    }

    private async Task<string?> GetSettingAsync(AppDbContext db, string key)
    {
        var setting = await db.Settings.FirstOrDefaultAsync(s => s.Key == key);
        return setting?.Value;
    }

    private async Task UpdateSettingAsync(AppDbContext db, string key, string value)
    {
        var setting = await db.Settings.FirstOrDefaultAsync(s => s.Key == key);
        if (setting == null)
        {
            setting = new Setting { Key = key, Value = value };
            db.Settings.Add(setting);
        }
        else
        {
            setting.Value = value;
        }
        await db.SaveChangesAsync();
    }
}
