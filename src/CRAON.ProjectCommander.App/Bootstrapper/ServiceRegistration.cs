using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using CRAON.ProjectCommander.Data;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Services;

namespace CRAON.ProjectCommander.App.Bootstrapper;

public static class ServiceRegistration
{
    private static string _natBaseUrl = "http://localhost:8000";

    public static ServiceProvider Build()
    {
        var services = new ServiceCollection();

        // 0. Logging
        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddConsole();
            builder.AddDebug();
        });

        // Database setup
        var dbPath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CRAON.ProjectCommander",
            "projectcommander.db"
        );

        var dbDir = System.IO.Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dbDir))
        {
            System.IO.Directory.CreateDirectory(dbDir);
        }

        services.AddDbContext<AppDbContext>(opt =>
            opt.UseSqlite($"Data Source={dbPath}")
        );

        // NAT Client - uses dynamic base URL from settings
        services.AddHttpClient<INatClient, NatClient>(client =>
        {
            client.BaseAddress = new Uri(_natBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        // Services
        services.AddScoped<IIdService, IdService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IWorkflowService, WorkflowService>();
        services.AddScoped<IProjectPlanImportService, ProjectPlanImportService>();
        services.AddScoped<IGitHubService, GitHubSyncService>();
        services.AddHostedService<GitHubSyncBackgroundService>();

        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Call this after database initialization to update NAT client base URL from settings
    /// </summary>
    public static async Task ConfigureFromSettingsAsync(IServiceProvider services)
    {
        try
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            
            var natUrlSetting = await db.Settings.FirstOrDefaultAsync(s => s.Key == "nat.base_url");
            if (natUrlSetting != null && !string.IsNullOrWhiteSpace(natUrlSetting.Value))
            {
                _natBaseUrl = natUrlSetting.Value;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading NAT settings: {ex.Message}");
        }
    }

    /// <summary>
    /// Gets the configured NAT base URL
    /// </summary>
    public static string GetNatBaseUrl() => _natBaseUrl;

    /// <summary>
    /// Checks if NAT is enabled in settings
    /// </summary>
    public static async Task<bool> IsNatEnabledAsync(IServiceProvider services)
    {
        try
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            
            var setting = await db.Settings.FirstOrDefaultAsync(s => s.Key == "nat.enabled");
            return setting?.Value?.ToLower() == "true";
        }
        catch
        {
            return false;
        }
    }
}
