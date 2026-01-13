using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using CRAON.ProjectCommander.App.ViewModels;
using CRAON.ProjectCommander.App.Views;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        ShowWelcomeScreen();
    }

    private void ShowWelcomeScreen()
    {
        ContentArea.Content = null;
    }

    private void ProjectsButton_Click(object sender, RoutedEventArgs e)
    {
        var viewModel = new ProjectsViewModel();
        var view = new ProjectsView { DataContext = viewModel };
        
        ContentArea.Content = view;
    }

    private async void TasksButton_Click(object sender, RoutedEventArgs e)
    {
        var viewModel = new TasksGridViewModel();
        var view = new TasksGridView { DataContext = viewModel };
        
        ContentArea.Content = view;
        
        // Initialize data after view is loaded
        await viewModel.InitializeAsync();
    }

    private void ImportPlanButton_Click(object sender, RoutedEventArgs e)
    {
        var viewModel = new ImportPlanViewModel();
        var view = new ImportPlanView { DataContext = viewModel };
        
        ContentArea.Content = view;
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var scope = App.Services.CreateScope();
            var natClient = scope.ServiceProvider.GetRequiredService<INatClient>();
            var githubService = scope.ServiceProvider.GetRequiredService<IGitHubService>();
            
            var viewModel = new SettingsViewModel(natClient, githubService);
            var view = new SettingsView { DataContext = viewModel };
            
            ContentArea.Content = view;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error opening Settings: {ex.Message}\n\n{ex.StackTrace}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ViewProjectsButton_Click(object sender, RoutedEventArgs e)
    {
        // Same as ProjectsButton_Click
        ProjectsButton_Click(sender, e);
    }

    private void ViewTasksButton_Click(object sender, RoutedEventArgs e)
    {
        // Same as TasksButton_Click
        TasksButton_Click(sender, e);
    }

    private void CreateProjectButton_Click(object sender, RoutedEventArgs e)
    {
        // Same as ProjectsButton_Click
        ProjectsButton_Click(sender, e);
    }
}