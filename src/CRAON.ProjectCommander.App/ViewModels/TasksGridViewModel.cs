using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CRAON.ProjectCommander.App.Commands;
using CRAON.ProjectCommander.Core.Enums;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.App.ViewModels;

public class TasksGridViewModel : ViewModelBase
{
    private ObservableCollection<TaskItem> _tasks = new();
    private ObservableCollection<Project> _projects = new();
    private TaskItem? _selectedTask;
    private string _filterProject = "All";
    private string _filterStatus = "All";
    private string _filterPriority = "All";

    public TasksGridViewModel()
    {
        CreateTaskCommand = new RelayCommand(_ => CreateTask());
        EditTaskCommand = new RelayCommand(_ => EditTask(), _ => SelectedTask != null);
        DeleteTaskCommand = new RelayCommand(_ => DeleteTask(), _ => SelectedTask != null);
        RefreshCommand = new AsyncRelayCommand(async _ => await LoadTasksAsync());
    }

    public async Task InitializeAsync()
    {
        await LoadProjectsAsync();
        await LoadTasksAsync();
    }

    public ObservableCollection<TaskItem> Tasks
    {
        get => _tasks;
        set => SetProperty(ref _tasks, value);
    }

    public ObservableCollection<Project> Projects
    {
        get => _projects;
        set => SetProperty(ref _projects, value);
    }

    public TaskItem? SelectedTask
    {
        get => _selectedTask;
        set => SetProperty(ref _selectedTask, value);
    }

    public string FilterProject
    {
        get => _filterProject;
        set
        {
            if (SetProperty(ref _filterProject, value))
            {
                _ = LoadTasksAsync();
            }
        }
    }

    public string FilterStatus
    {
        get => _filterStatus;
        set
        {
            if (SetProperty(ref _filterStatus, value))
            {
                _ = LoadTasksAsync();
            }
        }
    }

    public string FilterPriority
    {
        get => _filterPriority;
        set
        {
            if (SetProperty(ref _filterPriority, value))
            {
                _ = LoadTasksAsync();
            }
        }
    }

    public ICommand CreateTaskCommand { get; }
    public ICommand EditTaskCommand { get; }
    public ICommand DeleteTaskCommand { get; }
    public ICommand RefreshCommand { get; }

    private async Task LoadProjectsAsync()
    {
        try
        {
            using var scope = App.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            
            var projects = await context.Projects.OrderBy(p => p.Name).ToListAsync();
            Projects = new ObservableCollection<Project>(projects);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Error loading projects:\n{ex.Message}",
                "Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error
            );
        }
    }

    private async Task LoadTasksAsync()
    {
        try
        {
            using var scope = App.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            
            var query = context.Tasks.AsQueryable();

            if (FilterProject != "All")
            {
                query = query.Where(t => t.ProjectId == FilterProject);
            }

            if (FilterStatus != "All")
            {
                 var statusClean = FilterStatus.Replace(" ", "");
                 if (Enum.TryParse<ProjectTaskStatus>(statusClean, true, out var status))
                 {
                      query = query.Where(t => t.Status == status);
                 }
            }

            if (FilterPriority != "All")
            {
                 if (Enum.TryParse<Priority>(FilterPriority, true, out var priority))
                 {
                      query = query.Where(t => t.Priority == priority);
                 }
            }

            var tasks = await query.OrderBy(t => t.SortOrder).ThenBy(t => t.CreatedAt).ToListAsync();
            Tasks = new ObservableCollection<TaskItem>(tasks);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Error loading tasks:\n{ex.Message}",
                "Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error
            );
        }
    }

    private void CreateTask()
    {
        var dialog = new Views.TaskEditorDialog(null, Projects.ToList());
        if (dialog.ShowDialog() == true)
        {
            _ = LoadTasksAsync();
        }
    }

    private void EditTask()
    {
        if (SelectedTask == null) return;

        var dialog = new Views.TaskEditorDialog(SelectedTask, Projects.ToList());
        if (dialog.ShowDialog() == true)
        {
            _ = LoadTasksAsync();
        }
    }

    private async void DeleteTask()
    {
        if (SelectedTask == null) return;

        var result = System.Windows.MessageBox.Show(
            $"Are you sure you want to delete task '{SelectedTask.Title}'?\n\nThis will also delete all subtasks and activity history.",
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

                // Find and delete the task
                var task = await context.Tasks.FindAsync(SelectedTask.TaskId);
                if (task != null)
                {
                    // Delete subtasks
                    var subtasks = await context.Tasks.Where(t => t.ParentTaskId == task.TaskId).ToListAsync();
                    context.Tasks.RemoveRange(subtasks);

                    // Delete activities
                    var activities = await context.TaskActivities.Where(a => a.TaskId == task.TaskId).ToListAsync();
                    context.TaskActivities.RemoveRange(activities);

                    // Delete task
                    context.Tasks.Remove(task);
                    await context.SaveChangesAsync();
                }

                await LoadTasksAsync();

                System.Windows.MessageBox.Show(
                    "Task deleted successfully!",
                    "Success",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    $"Error deleting task:\n{ex.Message}",
                    "Error",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error
                );
            }
        }
    }
}
