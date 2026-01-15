using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CRAON.ProjectCommander.Services;

public class GitHubSyncBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly TimeSpan _defaultInterval = TimeSpan.FromMinutes(5);

    public GitHubSyncBackgroundService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var githubService = scope.ServiceProvider.GetRequiredService<IGitHubService>();
                
                await githubService.SyncTaskStatusesAsync();
            }
            catch (Exception ex)
            {
                // Log error but don't crash background service
                System.Diagnostics.Debug.WriteLine($"GitHub Sync Error: {ex.Message}");
            }

            var interval = await GetSyncIntervalAsync();
            await Task.Delay(interval, stoppingToken);
        }
    }

    private async Task<TimeSpan> GetSyncIntervalAsync()
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            
            var setting = await db.Settings.FirstOrDefaultAsync(s => s.Key == "github.sync_interval_minutes");
            if (setting != null && int.TryParse(setting.Value, out var minutes) && minutes > 0)
            {
                return TimeSpan.FromMinutes(minutes);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error reading sync interval: {ex.Message}");
        }
        
        return _defaultInterval;
    }
}
