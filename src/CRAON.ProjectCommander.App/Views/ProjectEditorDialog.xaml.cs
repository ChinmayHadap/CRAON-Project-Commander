using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.App.Views;

public partial class ProjectEditorDialog : Window
{
    private readonly Project? _existingProject;
    private bool _isEditMode;

    public ProjectEditorDialog(Project? existingProject)
    {
        InitializeComponent();
        _existingProject = existingProject;
        _isEditMode = existingProject != null;

        Title = _isEditMode ? "Edit Project" : "New Project";
        SaveButton.Content = _isEditMode ? "💾 Update" : "➕ Create";

        if (_isEditMode && existingProject != null)
        {
            ProjectIdTextBox.Text = existingProject.ProjectId;
            NameTextBox.Text = existingProject.Name;
            ClientTextBox.Text = existingProject.Client;
            
            // Set Status ComboBox
            foreach (System.Windows.Controls.ComboBoxItem item in StatusComboBox.Items)
            {
                if (item.Content.ToString() == existingProject.Status)
                {
                    StatusComboBox.SelectedItem = item;
                    break;
                }
            }
            
            // Set Priority ComboBox
            foreach (System.Windows.Controls.ComboBoxItem item in PriorityComboBox.Items)
            {
                if (item.Content.ToString() == existingProject.Priority)
                {
                    PriorityComboBox.SelectedItem = item;
                    break;
                }
            }
            
            DescriptionTextBox.Text = existingProject.Description;
        }
        else
        {
            // Generate ID when dialog loads
            using var scope = App.Services.CreateScope();
            var idService = scope.ServiceProvider.GetRequiredService<IIdService>();
            ProjectIdTextBox.Text = idService.NextProjectId();
        }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(NameTextBox.Text))
        {
            MessageBox.Show("Project name is required.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var scope = App.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            if (_isEditMode && _existingProject != null)
            {
                // Re-attach the entity to the new context
                var project = await context.Projects.FindAsync(_existingProject.ProjectId);
                if (project != null)
                {
                    project.Name = NameTextBox.Text.Trim();
                    project.Client = ClientTextBox.Text.Trim();
                    project.Status = (StatusComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "Planned";
                    project.Priority = (PriorityComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "P2";
                    project.Description = DescriptionTextBox.Text.Trim();
                    project.UpdatedAt = DateTime.UtcNow.ToString("o");

                    context.Projects.Update(project);
                }
            }
            else
            {
                // Create new project
                var project = new Project
                {
                    ProjectId = ProjectIdTextBox.Text,
                    Name = NameTextBox.Text.Trim(),
                    Client = ClientTextBox.Text.Trim(),
                    Status = (StatusComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "Planned",
                    Priority = (PriorityComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "P2",
                    Description = DescriptionTextBox.Text.Trim(),
                    CreatedAt = DateTime.UtcNow.ToString("o"),
                    UpdatedAt = DateTime.UtcNow.ToString("o")
                };

                context.Projects.Add(project);
            }

            await context.SaveChangesAsync();
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving project:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
