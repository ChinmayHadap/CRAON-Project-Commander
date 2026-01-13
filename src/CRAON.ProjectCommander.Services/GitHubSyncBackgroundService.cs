using CRAON.ProjectCommander.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CRAON.ProjectCommander.Services;

public class GitHubSyncBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(5);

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

            await Task.Delay(_checkInterval, stoppingToken);
        }
    }
}
