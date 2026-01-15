using System.Diagnostics;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using CRAON.ProjectCommander.App.Bootstrapper;
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    private Process? _natProcess;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Build DI container
        Services = ServiceRegistration.Build();

        // Initialize database (must happen before reading settings)
        using (var scope = Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await DbInitializer.InitializeAsync(context);
        }

        // Configure services from settings (after DB init)
        await ServiceRegistration.ConfigureFromSettingsAsync(Services);

        // Start NAT server only if enabled in settings
        var natEnabled = await ServiceRegistration.IsNatEnabledAsync(Services);
        if (natEnabled)
        {
            StartNatServer();
        }
        else
        {
            Debug.WriteLine("NAT server is disabled in settings");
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

            // Get NAT configuration from settings
            var natBaseUrl = ServiceRegistration.GetNatBaseUrl();
            var port = ExtractPortFromUrl(natBaseUrl);

            var natCommand = "nat";
            var natArgs = $"serve --port {port}";

            Debug.WriteLine($"Starting NAT server: {natCommand} {natArgs}");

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

            Debug.WriteLine($"NAT server started successfully on port {port}");
        }
        catch (Exception ex)
        {
            // NAT startup failed - show error to user
            Debug.WriteLine($"Failed to start NAT server: {ex.Message}");
            MessageBox.Show(
                $"Failed to start NAT AI server:\n{ex.Message}\n\nThe application will continue without AI features.",
                "NAT Server Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );
        }
    }

    private static int ExtractPortFromUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            return uri.Port > 0 ? uri.Port : 8000;
        }
        catch
        {
            return 8000; // default port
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

