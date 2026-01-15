using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CRAON.ProjectCommander.App.Commands;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Data;
using CRAON.ProjectCommander.Services.Security;

namespace CRAON.ProjectCommander.App.ViewModels;

public class SettingsViewModel : ViewModelBase
{
    private readonly INatClient _natClient;
    private readonly IGitHubService _githubService;

    private bool _natEnabled;
    private string _natBaseUrl = "";
    private bool _autoFillRemark;
    private string _databasePath = "";
    private bool _isNatAvailable;
    private bool _isTesting;
    
    // GitHub settings
    private string _githubToken = "";
    private string _githubOwner = "";
    private string _githubRepo = "";
    private bool _githubAutoSync;
    private bool _isTestingGitHub;

    // Sync Status
    private string _lastSyncStatus = "";
    private string _lastSyncMessage = "";
    private string _lastSyncTime = "";

    public SettingsViewModel(INatClient natClient, IGitHubService githubService)
    {
        _natClient = natClient;
        _githubService = githubService;

        TestConnectionCommand = new AsyncRelayCommand(async _ => await TestNatConnectionAsync());
        SaveCommand = new AsyncRelayCommand(async _ => await SaveSettingsAsync());
        TestGitHubCommand = new AsyncRelayCommand(async _ => await TestGitHubConnectionAsync());
        SyncNowCommand = new AsyncRelayCommand(async _ => await SyncNowAsync());

        _ = LoadSettingsAsync();
        LoadDatabasePath();
        _ = CheckNatAvailabilityAsync(); // Check NAT on load
    }

    public bool NatEnabled
    {
        get => _natEnabled;
        set => SetProperty(ref _natEnabled, value);
    }

    public string NatBaseUrl
    {
        get => _natBaseUrl;
        set => SetProperty(ref _natBaseUrl, value);
    }

    public bool AutoFillRemark
    {
        get => _autoFillRemark;
        set => SetProperty(ref _autoFillRemark, value);
    }

    public string DatabasePath
    {
        get => _databasePath;
        set => SetProperty(ref _databasePath, value);
    }

    public bool IsNatAvailable
    {
        get => _isNatAvailable;
        set => SetProperty(ref _isNatAvailable, value);
    }

    public bool IsTesting
    {
        get => _isTesting;
        set => SetProperty(ref _isTesting, value);
    }
    
    // GitHub properties
    public string GitHubToken
    {
        get => _githubToken;
        set => SetProperty(ref _githubToken, value);
    }
    
    public string GitHubOwner
    {
        get => _githubOwner;
        set => SetProperty(ref _githubOwner, value);
    }
    
    public string GitHubRepo
    {
        get => _githubRepo;
        set => SetProperty(ref _githubRepo, value);
    }
    
    public bool GitHubAutoSync
    {
        get => _githubAutoSync;
        set => SetProperty(ref _githubAutoSync, value);
    }
    
    public bool IsTestingGitHub
    {
        get => _isTestingGitHub;
        set => SetProperty(ref _isTestingGitHub, value);
    }

    public string LastSyncStatus
    {
        get => _lastSyncStatus;
        set => SetProperty(ref _lastSyncStatus, value);
    }

    public string LastSyncMessage
    {
        get => _lastSyncMessage;
        set => SetProperty(ref _lastSyncMessage, value);
    }

    public string LastSyncTime
    {
        get => _lastSyncTime;
        set => SetProperty(ref _lastSyncTime, value);
    }

    public ICommand TestConnectionCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand TestGitHubCommand { get; }
    public ICommand SyncNowCommand { get; }

    private async Task LoadSettingsAsync()
    {
        using var scope = App.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        
        var settings = await context.Settings.ToDictionaryAsync(s => s.Key, s => s.Value);

        NatEnabled = settings.GetValueOrDefault("nat.enabled", "false") == "true";
        NatBaseUrl = settings.GetValueOrDefault("nat.base_url", "http://localhost:8000");
        AutoFillRemark = settings.GetValueOrDefault("nat.auto_fill_remark", "false") == "true";

        // Load GitHub settings
        // Decrypt token (handles both encrypted and legacy plaintext)
        var encryptedToken = settings.GetValueOrDefault("github.token", "");
        GitHubToken = EncryptionService.Unprotect(encryptedToken) ?? "";
        
        GitHubOwner = settings.GetValueOrDefault("github.owner", "");
        GitHubRepo = settings.GetValueOrDefault("github.repo", "");
        GitHubAutoSync = settings.GetValueOrDefault("github.auto_sync", "false") == "true";

        // Sync Status
        LastSyncStatus = settings.GetValueOrDefault("github.sync_status", "Never");
        LastSyncMessage = settings.GetValueOrDefault("github.sync_message", "");
        
        var lastSyncStr = settings.GetValueOrDefault("github.last_sync", "");
        if (DateTime.TryParse(lastSyncStr, out var date))
        {
            LastSyncTime = date.ToLocalTime().ToString("g");
        }
        else
        {
            LastSyncTime = "Never";
        }
    }

    private void LoadDatabasePath()
    {
        var dbPath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CRAON.ProjectCommander",
            "projectcommander.db"
        );
        DatabasePath = dbPath;
    }

    private async Task CheckNatAvailabilityAsync()
    {
        // Silently check NAT availability on page load
        try
        {
            IsNatAvailable = await _natClient.IsAvailableAsync();
        }
        catch
        {
            IsNatAvailable = false;
        }
    }

    private async Task TestNatConnectionAsync()
    {
        IsTesting = true;
        IsNatAvailable = false;

        try
        {
            var available = await _natClient.IsAvailableAsync();
            IsNatAvailable = available;

            System.Windows.MessageBox.Show(
                available ? "✓ NAT connection successful!" : "✗ NAT is not available. Make sure the sidecar is running.",
                "NAT Connection Test",
                System.Windows.MessageBoxButton.OK,
                available ? System.Windows.MessageBoxImage.Information : System.Windows.MessageBoxImage.Warning
            );
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Error testing NAT connection:\n{ex.Message}",
                "Connection Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error
            );
        }
        finally
        {
            IsTesting = false;
        }
    }

    private async Task SaveSettingsAsync()
    {
        try
        {
            using var scope = App.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            
            await UpdateSettingAsync(context, "nat.enabled", NatEnabled.ToString().ToLower());
            await UpdateSettingAsync(context, "nat.base_url", NatBaseUrl);
            await UpdateSettingAsync(context, "nat.auto_fill_remark", AutoFillRemark.ToString().ToLower());

            // GitHub settings
            // Encrypt token before saving
            var encryptedToken = EncryptionService.Protect(GitHubToken) ?? "";
            await UpdateSettingAsync(context, "github.token", encryptedToken);
            
            await UpdateSettingAsync(context, "github.owner", GitHubOwner);
            await UpdateSettingAsync(context, "github.repo", GitHubRepo);
            await UpdateSettingAsync(context, "github.auto_sync", GitHubAutoSync.ToString().ToLower());
            await UpdateSettingAsync(context, "github.last_sync", DateTime.UtcNow.ToString("o"));

            await context.SaveChangesAsync();

            System.Windows.MessageBox.Show(
                "Settings saved successfully!",
                "Success",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information
            );
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Error saving settings:\n{ex.Message}",
                "Save Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error
            );
        }
    }

    private async Task UpdateSettingAsync(AppDbContext context, string key, string value)
    {
        var setting = await context.Settings.FirstOrDefaultAsync(s => s.Key == key);
        if (setting != null)
        {
            setting.Value = value;
        }
        else
        {
            context.Settings.Add(new Core.Models.Setting { Key = key, Value = value });
        }
    }

    private async Task TestGitHubConnectionAsync()
    {
        IsTestingGitHub = true;
        try
        {
            var (isSuccess, errorMessage) = await _githubService.TestConnectionAsync(GitHubToken, GitHubOwner, GitHubRepo);
            
            System.Windows.MessageBox.Show(
                isSuccess ? "✓ GitHub connection successful!" : $"X {errorMessage}",
                "GitHub Connection Test",
                System.Windows.MessageBoxButton.OK,
                isSuccess ? System.Windows.MessageBoxImage.Information : System.Windows.MessageBoxImage.Warning
            );
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Error testing GitHub connection:\n{ex.Message}",
                "Connection Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error
            );
        }
        finally
        {
            IsTestingGitHub = false;
        }
    }

    private async Task SyncNowAsync()
    {
        IsTestingGitHub = true;
        try
        {
            // First save current settings to ensure service uses latest values
            await SaveSettingsAsync();
            
            await _githubService.SyncTaskStatusesAsync();
            
            // Reload to show update status
            await LoadSettingsAsync();
            
            System.Windows.MessageBox.Show(
                "Sync completed successfully!",
                "GitHub Sync",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information
            );
        }
        catch (Exception ex)
        {
            // Reload to show failed status
            await LoadSettingsAsync();

            System.Windows.MessageBox.Show(
                $"Error syncing with GitHub:\n{ex.Message}",
                "Sync Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error
            );
        }
        finally
        {
            IsTestingGitHub = false;
        }
    }
}
