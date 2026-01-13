using System.Windows;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Models;
using CRAON.ProjectCommander.Core.Contracts;
using CRAON.ProjectCommander.Data;

namespace CRAON.ProjectCommander.App.Views;

public partial class TaskEditorDialog : Window
{
    private readonly TaskItem? _existingTask;
    private readonly List<Project> _projects;
    private bool _isEditMode;

    public TaskEditorDialog(TaskItem? existingTask, List<Project> projects)
    {
        InitializeComponent();
        _existingTask = existingTask;
        _projects = projects;
        _isEditMode = existingTask != null;

        Title = _isEditMode ? "Edit Task" : "New Task";
        SaveButton.Content = _isEditMode ? "💾 Update" : "➕ Create";

        // Populate project dropdown
        ProjectComboBox.ItemsSource = _projects;
        if (_projects.Any())
        {
            ProjectComboBox.SelectedIndex = 0;
        }

        if (_isEditMode && existingTask != null)
        {
            LoadExistingTask(existingTask);
        }
        else
        {
            // Generate ID when dialog loads
            using var scope = App.Services.CreateScope();
            var idService = scope.ServiceProvider.GetRequiredService<IIdService>();
            TaskIdTextBox.Text = idService.NextTaskId();
            AssigneeTextBox.Text = "Chinmay"; // Default assignee
        }
    }

    private void LoadExistingTask(TaskItem task)
    {
        TaskIdTextBox.Text = task.TaskId;
        TitleTextBox.Text = task.Title;
        
        // Set Project
        var project = _projects.FirstOrDefault(p => p.ProjectId == task.ProjectId);
        if (project != null)
        {
            ProjectComboBox.SelectedItem = project;
        }

        // Set Status
        foreach (System.Windows.Controls.ComboBoxItem item in StatusComboBox.Items)
        {
            if (item.Content.ToString() == task.Status)
            {
                StatusComboBox.SelectedItem = item;
                break;
            }
        }

        // Set Priority
        foreach (System.Windows.Controls.ComboBoxItem item in PriorityComboBox.Items)
        {
            if (item.Content.ToString() == task.Priority)
            {
                PriorityComboBox.SelectedItem = item;
                break;
            }
        }

        NotesTextBox.Text = task.Notes;
        RemarkTextBox.Text = task.Remark;
        AssigneeTextBox.Text = task.Assignee;
        DueDatePicker.Text = task.DueDate;
        TagsTextBox.Text = task.Tags;
        GitBranchTextBox.Text = task.GitBranch;
        GitCommitTextBox.Text = task.GitCommit;
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
        {
            MessageBox.Show("Task title is required.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (ProjectComboBox.SelectedItem == null)
        {
            MessageBox.Show("Please select a project.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var scope = App.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var taskService = scope.ServiceProvider.GetRequiredService<ITaskService>();

            var selectedProject = (Project)ProjectComboBox.SelectedItem;

            if (_isEditMode && _existingTask != null)
            {
                // Re-attach the entity to the new context
                var task = await context.Tasks.FindAsync(_existingTask.TaskId);
                if (task != null)
                {
                    task.Title = TitleTextBox.Text.Trim();
                    task.ProjectId = selectedProject.ProjectId;
                    task.Status = (StatusComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "To Do";
                    task.Priority = (PriorityComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "P2";
                    task.Notes = NotesTextBox.Text.Trim();
                    task.Remark = RemarkTextBox.Text.Trim();
                    task.Assignee = AssigneeTextBox.Text.Trim();
                    task.DueDate = string.IsNullOrWhiteSpace(DueDatePicker.Text) ? null : DueDatePicker.Text;
                    task.Tags = TagsTextBox.Text.Trim();
                    task.GitBranch = GitBranchTextBox.Text.Trim();
                    task.GitCommit = GitCommitTextBox.Text.Trim();

                    await taskService.UpdateTaskAsync(task);
                }
            }
            else
            {
                // Create new task
                var task = new TaskItem
                {
                    TaskId = TaskIdTextBox.Text,
                    ProjectId = selectedProject.ProjectId,
                    Title = TitleTextBox.Text.Trim(),
                    Status = (StatusComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "To Do",
                    Priority = (PriorityComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "P2",
                    Notes = NotesTextBox.Text.Trim(),
                    Remark = RemarkTextBox.Text.Trim(),
                    Assignee = AssigneeTextBox.Text.Trim(),
                    DueDate = string.IsNullOrWhiteSpace(DueDatePicker.Text) ? null : DueDatePicker.Text,
                    Tags = TagsTextBox.Text.Trim(),
                    GitBranch = GitBranchTextBox.Text.Trim(),
                    GitCommit = GitCommitTextBox.Text.Trim(),
                    SortOrder = 0
                };

                await taskService.CreateTaskAsync(task);
            }

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving task:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void FillRemarkButton_Click(object sender, RoutedEventArgs e)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
        {
            MessageBox.Show("Please enter a task title first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(NotesTextBox.Text))
        {
            MessageBox.Show("Please enter task notes first. NAT needs context to generate a remark.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            FillRemarkButton.IsEnabled = false;
            FillRemarkButton.Content = "⏳ Generating...";

            using var scope = App.Services.CreateScope();
            var natClient = scope.ServiceProvider.GetRequiredService<INatClient>();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            
            // Check NAT availability
            var isAvailable = await natClient.IsAvailableAsync();
            if (!isAvailable)
            {
                MessageBox.Show(
                    "NAT service is not available. Please ensure the NAT sidecar is running.",
                    "NAT Unavailable",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                return;
            }

            // Build craon.task.v1 payload
            var payload = new
            {
                schema = "craon.task.v1",
                task = new
                {
                    task_id = TaskIdTextBox.Text,
                    title = TitleTextBox.Text.Trim(),
                    status = (StatusComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "To Do",
                    priority = (PriorityComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "P2",
                    notes = NotesTextBox.Text.Trim(),
                    tags = TagsTextBox.Text.Trim().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                }
            };

            // Call NAT /generate endpoint
            var payloadJson = JsonSerializer.Serialize(payload);
            var response = await natClient.GenerateAsync<NatTaskRemarkV1>(payloadJson);

            if (response?.Value != null)
            {
                // Apply next_actions
                if (response.Value.NextActions != null && response.Value.NextActions.Any())
                {
                    foreach (var action in response.Value.NextActions)
                    {
                        if (action.Field == "remark" && !string.IsNullOrWhiteSpace(action.Value))
                        {
                            RemarkTextBox.Text = action.Value;
                            break;
                        }
                    }
                }

                // Log NAT run
                var natRun = new NatRun
                {
                    EntityType = "task",
                    EntityId = TaskIdTextBox.Text,
                    RequestJson = JsonSerializer.Serialize(payload),
                    ResponseJson = JsonSerializer.Serialize(response),
                    Schema = "craon.task.v1",
                    Confidence = response.Value.Confidence,
                    CreatedAt = DateTime.UtcNow.ToString("o")
                };
                context.NatRuns.Add(natRun);
                await context.SaveChangesAsync();

                MessageBox.Show(
                    $"Remark generated successfully!\nConfidence: {response.Value.Confidence:P0}",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            else
            {
                MessageBox.Show(
                    "NAT returned an empty response. Please try again.",
                    "No Response",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error calling NAT service:\n{ex.Message}",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
        finally
        {
            FillRemarkButton.IsEnabled = true;
            FillRemarkButton.Content = "🤖 Fill";
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
