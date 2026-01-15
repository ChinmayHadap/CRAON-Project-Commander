using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using CRAON.ProjectCommander.App.Commands;
using CRAON.ProjectCommander.Core.Enums;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.App.ViewModels;

public class ProjectsViewModel : ViewModelBase
{
    private ObservableCollection<Project> _projects = new();
    private Project? _selectedProject;
    private string _filterStatus = "All";

    public ProjectsViewModel()
    {
        CreateProjectCommand = new RelayCommand(_ => CreateProject());
        EditProjectCommand = new RelayCommand(_ => EditProject(), _ => SelectedProject != null);
        DeleteProjectCommand = new RelayCommand(_ => DeleteProject(), _ => SelectedProject != null);
        RefreshCommand = new AsyncRelayCommand(async _ => await LoadProjectsAsync());
        ExportJsonCommand = new AsyncRelayCommand(async _ => await ExportToJsonAsync());
        ExportCsvCommand = new AsyncRelayCommand(async _ => await ExportToCsvAsync());

        _ = LoadProjectsAsync();
    }

    public ObservableCollection<Project> Projects
    {
        get => _projects;
        set => SetProperty(ref _projects, value);
    }

    public Project? SelectedProject
    {
        get => _selectedProject;
        set => SetProperty(ref _selectedProject, value);
    }

    public string FilterStatus
    {
        get => _filterStatus;
        set
        {
            if (SetProperty(ref _filterStatus, value))
            {
                _ = LoadProjectsAsync();
            }
        }
    }

    public ICommand CreateProjectCommand { get; }
    public ICommand EditProjectCommand { get; }
    public ICommand DeleteProjectCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ExportJsonCommand { get; }
    public ICommand ExportCsvCommand { get; }

    private async Task LoadProjectsAsync()
    {
        using var scope = App.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        
        var query = context.Projects.AsQueryable();

        if (FilterStatus != "All")
        {
            if (Enum.TryParse<ProjectStatus>(FilterStatus, true, out var status))
            {
                query = query.Where(p => p.Status == status);
            }
        }

        var projects = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
        Projects = new ObservableCollection<Project>(projects);
    }

    private void CreateProject()
    {
        var dialog = new Views.ProjectEditorDialog(null);
        if (dialog.ShowDialog() == true)
        {
            _ = LoadProjectsAsync();
        }
    }

    private void EditProject()
    {
        if (SelectedProject == null) return;

        var dialog = new Views.ProjectEditorDialog(SelectedProject);
        if (dialog.ShowDialog() == true)
        {
            _ = LoadProjectsAsync();
        }
    }

    private async void DeleteProject()
    {
        if (SelectedProject == null) return;

        var result = System.Windows.MessageBox.Show(
            $"Are you sure you want to delete project '{SelectedProject.Name}'?\n\nThis will also delete all associated tasks.",
            "Confirm Delete",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning
        );

        if (result == System.Windows.MessageBoxResult.Yes)
        {
            try
            {
                using var scope = App.Services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                
                // Delete associated tasks first
                var tasks = await context.Tasks.Where(t => t.ProjectId == SelectedProject.ProjectId).ToListAsync();
                context.Tasks.RemoveRange(tasks);

                // Delete project
                context.Projects.Remove(SelectedProject);
                await context.SaveChangesAsync();

                await LoadProjectsAsync();

                System.Windows.MessageBox.Show(
                    "Project deleted successfully!",
                    "Success",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    $"Error deleting project:\n{ex.Message}",
                    "Error",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error
                );
            }
        }
    }

    private async Task ExportToJsonAsync()
    {
        try
        {
            var saveDialog = new SaveFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                FileName = $"projects_with_tasks_export_{DateTime.Now:yyyyMMdd_HHmmss}.json",
                Title = "Export Projects with Tasks to JSON"
            };

            if (saveDialog.ShowDialog() == true)
            {
                using var scope = App.Services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                
                // Get all projects
                var projects = await context.Projects.OrderBy(p => p.ProjectId).ToListAsync();
                
                // Get all tasks - Status is enum, sort by enum value? Or keep as is?
                var allTasks = await context.Tasks.OrderBy(t => t.ProjectId).ThenBy(t => t.SortOrder).ToListAsync();
                
                // Build hierarchical structure
                var exportData = projects.Select(p => new
                {
                    project = new
                    {
                        p.ProjectId,
                        p.Name,
                        p.Client,
                        Status = p.Status.ToString(),
                        Priority = p.Priority.ToString(),
                        p.Description,
                        p.CreatedAt,
                        p.UpdatedAt
                    },
                    tasks = allTasks
                        .Where(t => t.ProjectId == p.ProjectId && t.ParentTaskId == null)
                        .Select(t => new
                        {
                            t.TaskId,
                            t.Title,
                            Status = t.Status.ToString(),
                            Priority = t.Priority.ToString(),
                            t.Notes,
                            t.Remark,
                            t.Assignee,
                            t.DueDate,
                            t.Tags,
                            t.GitBranch,
                            t.GitCommit,
                            t.CreatedAt,
                            t.UpdatedAt,
                            subtasks = allTasks
                                .Where(st => st.ParentTaskId == t.TaskId)
                                .Select(st => new
                                {
                                    st.TaskId,
                                    st.Title,
                                    Status = st.Status.ToString(),
                                    Priority = st.Priority.ToString(),
                                    st.Notes,
                                    st.Remark,
                                    st.Assignee,
                                    st.DueDate,
                                    st.Tags,
                                    st.CreatedAt,
                                    st.UpdatedAt
                                })
                                .ToList()
                        })
                        .ToList()
                }).ToList();
                
                var options = new JsonSerializerOptions { WriteIndented = true };
                // Using ToString() in projection above, so no need for converter if I project properties manually.
                // But wait, I am projecting anonymously. p.Status is Enum.
                // So I'm relying on Enum being passed. 
                // Ah, I changed `Status` property to `Status = p.Status.ToString()` in the anonymous object.
                // This ensures string output. Good.
                
                var json = JsonSerializer.Serialize(exportData, options);
                
                await File.WriteAllTextAsync(saveDialog.FileName, json);

                var taskCount = allTasks.Count;
                var mainTaskCount = allTasks.Count(t => t.ParentTaskId == null);
                var subtaskCount = allTasks.Count(t => t.ParentTaskId != null);

                System.Windows.MessageBox.Show(
                    $"Exported successfully:\n\n" +
                    $"• {projects.Count} projects\n" +
                    $"• {mainTaskCount} tasks\n" +
                    $"• {subtaskCount} subtasks\n\n" +
                    $"File: {saveDialog.FileName}",
                    "Export Successful",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information
                );
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Error exporting to JSON:\n{ex.Message}",
                "Export Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error
            );
        }
    }

    private async Task ExportToCsvAsync()
    {
        try
        {
            var saveDialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = $"projects_with_tasks_export_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                Title = "Export Projects with Tasks to CSV"
            };

            if (saveDialog.ShowDialog() == true)
            {
                using var scope = App.Services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                
                var projects = await context.Projects.OrderBy(p => p.ProjectId).ToListAsync();
                var allTasks = await context.Tasks.OrderBy(t => t.ProjectId).ThenBy(t => t.SortOrder).ToListAsync();
                
                var csv = new StringBuilder();
                csv.AppendLine("Type,ID,ProjectID,ParentTaskID,Name/Title,Status,Priority,Client,Assignee,DueDate,Notes,Tags,CreatedAt");
                
                foreach (var project in projects)
                {
                    // Export project row - Enum.ToString() is implicit in string interpolation
                    csv.AppendLine($"PROJECT,\"{project.ProjectId}\",,,\"{EscapeCsv(project.Name)}\",\"{project.Status}\",\"{project.Priority}\",\"{EscapeCsv(project.Client)}\",,,,\"{project.CreatedAt:o}\"");
                    
                    // Export tasks for this project
                    var projectTasks = allTasks.Where(t => t.ProjectId == project.ProjectId && t.ParentTaskId == null).ToList();
                    foreach (var task in projectTasks)
                    {
                        csv.AppendLine($"TASK,\"{task.TaskId}\",\"{task.ProjectId}\",,\"{EscapeCsv(task.Title)}\",\"{task.Status}\",\"{task.Priority}\",,\"{EscapeCsv(task.Assignee)}\",\"{task.DueDate:o}\",\"{EscapeCsv(task.Notes)}\",\"{EscapeCsv(task.Tags)}\",\"{task.CreatedAt:o}\"");
                        
                        // Export subtasks
                        var subtasks = allTasks.Where(st => st.ParentTaskId == task.TaskId).ToList();
                        foreach (var subtask in subtasks)
                        {
                            csv.AppendLine($"SUBTASK,\"{subtask.TaskId}\",\"{subtask.ProjectId}\",\"{subtask.ParentTaskId}\",\"{EscapeCsv(subtask.Title)}\",\"{subtask.Status}\",\"{subtask.Priority}\",,\"{EscapeCsv(subtask.Assignee)}\",\"{subtask.DueDate:o}\",\"{EscapeCsv(subtask.Notes)}\",\"{EscapeCsv(subtask.Tags)}\",\"{subtask.CreatedAt:o}\"");
                        }
                    }
                    
                    // Add blank line between projects
                    csv.AppendLine();
                }
                
                await File.WriteAllTextAsync(saveDialog.FileName, csv.ToString());

                var taskCount = allTasks.Count;
                var mainTaskCount = allTasks.Count(t => t.ParentTaskId == null);
                var subtaskCount = allTasks.Count(t => t.ParentTaskId != null);

                System.Windows.MessageBox.Show(
                    $"Exported successfully:\n\n" +
                    $"• {projects.Count} projects\n" +
                    $"• {mainTaskCount} tasks\n" +
                    $"• {subtaskCount} subtasks\n\n" +
                    $"File: {saveDialog.FileName}",
                    "Export Successful",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information
                );
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Error exporting to CSV:\n{ex.Message}",
                "Export Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error
            );
        }
    }

    private string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return value.Replace("\"", "\"\"");
    }
}
