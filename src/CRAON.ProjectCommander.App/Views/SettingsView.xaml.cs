using System.Windows;
using System.Windows.Controls;
using CRAON.ProjectCommander.App.ViewModels;

namespace CRAON.ProjectCommander.App.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        Loaded += SettingsView_Loaded;
    }

    private void SettingsView_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel viewModel && !string.IsNullOrEmpty(viewModel.GitHubToken))
        {
            GitHubTokenBox.Password = viewModel.GitHubToken;
        }
    }

    private void GitHubTokenBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel viewModel)
        {
            viewModel.GitHubToken = ((PasswordBox)sender).Password;
        }
    }
}
