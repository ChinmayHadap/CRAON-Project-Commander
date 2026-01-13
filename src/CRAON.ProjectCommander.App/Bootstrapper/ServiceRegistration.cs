using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using CRAON.ProjectCommander.Data;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Services;

namespace CRAON.ProjectCommander.App.Bootstrapper;

public static class ServiceRegistration
{
    public static ServiceProvider Build()
    {
        var services = new ServiceCollection();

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

        // NAT Client
        services.AddHttpClient<INatClient, NatClient>(client =>
        {
            client.BaseAddress = new Uri("http://localhost:8000");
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
}
