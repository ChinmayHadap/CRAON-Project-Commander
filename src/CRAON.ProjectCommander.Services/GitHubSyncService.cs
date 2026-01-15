using System;
using CRAON.ProjectCommander.Core.Enums;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Data;
using CRAON.ProjectCommander.Services.Security;
using CRAON.ProjectCommander.Services.Utilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Octokit;

namespace CRAON.ProjectCommander.Services;

public class GitHubSyncService : IGitHubService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<GitHubSyncService> _logger;
    private GitHubClient? _client;

    public GitHubSyncService(IServiceScopeFactory scopeFactory, ILogger<GitHubSyncService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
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

        var encryptedToken = await GetSettingAsync(db, "github.token");
        var token = EncryptionService.Unprotect(encryptedToken);
        
        var owner = await GetSettingAsync(db, "github.owner");
        var repo = await GetSettingAsync(db, "github.repo");

        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(repo))
             throw new Exception("GitHub credentials not configured.");

        _client = CreateClient(token!);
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

    public async Task SyncTaskStatusesAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var enabledStr = await GetSettingAsync(db, "github.auto_sync");
        var enabled = bool.TryParse(enabledStr, out var result) && result;
        
        if (!enabled) return;

        try 
        {
            var lastSyncStr = await GetSettingAsync(db, "github.last_sync");
            var lastSync = DateTime.TryParse(lastSyncStr, out var date) ? date : DateTime.UtcNow.AddDays(-7);
            
            var commits = await FetchRecentCommitsAsync(lastSync);

            // Collect all updates without saving
            var updatedTasks = 0;
            foreach (var commit in commits)
            {
                var taskIds = CommitMessageParser.ExtractTaskIds(commit.Message);
                foreach (var taskId in taskIds)
                {
                    if (UpdateTaskStatus(db, taskId, commit))
                    {
                        updatedTasks++;
                    }
                }
            }

            // Update last sync time and status
            var now = DateTime.UtcNow.ToString("o");
            SetSetting(db, "github.last_sync", now);
            SetSetting(db, "github.sync_status", "Success");
            SetSetting(db, "github.sync_message", $"Synced {commits.Count} commits, updated {updatedTasks} tasks.");

            await db.SaveChangesAsync();
            _logger.LogInformation($"GitHub Sync: Updated {updatedTasks} tasks from {commits.Count} commits");
        }
        catch (Exception ex)
        {
            // Log failure to DB
            SetSetting(db, "github.last_sync", DateTime.UtcNow.ToString("o"));
            SetSetting(db, "github.sync_status", "Failed");
            SetSetting(db, "github.sync_message", ex.Message);
            await db.SaveChangesAsync();
            
            _logger.LogError(ex, "GitHub Sync failed");

            // Re-throw so caller (ViewModel) knows it failed
            throw; 
        }
    }

    /// <summary>
    /// Updates task status based on commit info. Does NOT save - caller must call SaveChangesAsync.
    /// Returns true if task was found and potentially modified.
    /// </summary>
    private bool UpdateTaskStatus(AppDbContext db, string taskId, GitHubCommitInfo commit)
    {
        var task = db.Tasks.FirstOrDefault(t => t.TaskId == taskId);
        if (task == null) return false;

        var isFirstCommit = string.IsNullOrEmpty(task.GitCommit);
        var isClosing = CommitMessageParser.IsClosingCommit(commit.Message);

        // Rule 1: First commit → In Progress
        if (isFirstCommit && task.Status == ProjectTaskStatus.ToDo)
        {
            task.Status = ProjectTaskStatus.InProgress;
        }

        // Rule 2: Closing commit → Done
        if (isClosing)
        {
            task.Status = ProjectTaskStatus.Done;
        }

        // Update git fields
        task.GitCommit = commit.Sha;
        task.UpdatedAt = DateTime.UtcNow;

        return true;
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

    /// <summary>
    /// Sets a setting value without saving. Caller must call SaveChangesAsync.
    /// </summary>
    private void SetSetting(AppDbContext db, string key, string value)
    {
        var setting = db.Settings.FirstOrDefault(s => s.Key == key);
        if (setting == null)
        {
            setting = new Setting { Key = key, Value = value };
            db.Settings.Add(setting);
        }
        else
        {
            setting.Value = value;
        }
    }

    private async Task UpdateSettingAsync(AppDbContext db, string key, string value)
    {
        SetSetting(db, key, value);
        await db.SaveChangesAsync();
    }
}
