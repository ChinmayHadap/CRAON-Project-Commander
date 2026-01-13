using System.Diagnostics;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    private Process? _natProcess;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Start NAT server automatically
        StartNatServer();

        // Build DI container
        Services = Bootstrapper.ServiceRegistration.Build();

        // Initialize database
        using (var scope = Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await DbInitializer.InitializeAsync(context);
        }

        // Start Background Services
        var hostedServices = Services.GetServices<IHostedService>();
        foreach (var service in hostedServices)
        {
            await service.StartAsync(CancellationToken.None);
        }

        // Show main window
        var main = new MainWindow();
        main.Show();
    }

    private void StartNatServer()
    {
        try
        {
            // Check if NAT is already running
            var existingNat = Process.GetProcessesByName("nat");
            if (existingNat.Length > 0)
            {
                Debug.WriteLine("NAT server already running");
                return;
            }

            // NAT configuration - Update these paths as needed
            var natCommand = "nat"; // Or "python" if using Python
            var natArgs = "serve --port 8000"; // Add --function-dir if needed

            // Try to start NAT
            _natProcess = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = natCommand,
                    Arguments = natArgs,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
                }
            };

            _natProcess.OutputDataReceived += (sender, args) =>
            {
                if (!string.IsNullOrEmpty(args.Data))
                {
                    Debug.WriteLine($"NAT: {args.Data}");
                }
            };

            _natProcess.ErrorDataReceived += (sender, args) =>
            {
                if (!string.IsNullOrEmpty(args.Data))
                {
                    Debug.WriteLine($"NAT Error: {args.Data}");
                }
            };

            _natProcess.Start();
            _natProcess.BeginOutputReadLine();
            _natProcess.BeginErrorReadLine();

            Debug.WriteLine("NAT server started successfully");
        }
        catch (Exception ex)
        {
            // NAT startup failed - app will work without AI features
            Debug.WriteLine($"Failed to start NAT server: {ex.Message}");
            Debug.WriteLine("Application will run without AI features");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Stop NAT server when app closes
        try
        {
            if (_natProcess != null && !_natProcess.HasExited)
            {
                _natProcess.Kill();
                _natProcess.Dispose();
                Debug.WriteLine("NAT server stopped");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error stopping NAT: {ex.Message}");
        }

        base.OnExit(e);
    }
}
