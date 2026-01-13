using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using CRAON.ProjectCommander.App.Commands;
using CRAON.ProjectCommander.App.ViewModels;
using CRAON.ProjectCommander.Core.Interfaces;
using CRAON.ProjectCommander.Core.Contracts;

namespace CRAON.ProjectCommander.App.ViewModels;

public class ImportPlanViewModel : ViewModelBase
{
    private string _jsonInput = "";
    private bool _runNatForAllTasks = false;
    private bool _isImporting = false;
    private string _resultMessage = "";
    private Visibility _resultVisibility = Visibility.Collapsed;

    public string JsonInput
    {
        get => _jsonInput;
        set => SetProperty(ref _jsonInput, value);
    }

    public bool RunNatForAllTasks
    {
        get => _runNatForAllTasks;
        set => SetProperty(ref _runNatForAllTasks, value);
    }

    public bool IsImporting
    {
        get => _isImporting;
        set => SetProperty(ref _isImporting, value);
    }

    public string ResultMessage
    {
        get => _resultMessage;
        set => SetProperty(ref _resultMessage, value);
    }

    public Visibility ResultVisibility
    {
        get => _resultVisibility;
        set => SetProperty(ref _resultVisibility, value);
    }

    public ICommand ImportCommand { get; }
    public ICommand ClearCommand { get; }

    public ImportPlanViewModel()
    {
        ImportCommand = new AsyncRelayCommand(async _ => await ImportPlanAsync());
        ClearCommand = new RelayCommand(_ => Clear());
    }

    private async Task ImportPlanAsync()
    {
        // Validation
        if (string.IsNullOrWhiteSpace(JsonInput))
        {
            ShowResult("⚠️ Please paste a JSON project plan first.", false);
            return;
        }

        try
        {
            IsImporting = true;
            ResultVisibility = Visibility.Collapsed;

            using var scope = App.Services.CreateScope();
            var importService = scope.ServiceProvider.GetRequiredService<IProjectPlanImportService>();

            // Detect if this is a batch import (JSONL format - multiple lines)
            var lines = JsonInput.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var nonEmptyLines = lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToList();

            if (nonEmptyLines.Count > 1)
            {
                // Batch import (JSONL format) - create new scope for each line
                var projectsImported = 0;
                var projectsFailed = 0;
                var totalTasksCreated = 0;
                var totalTasksUpdated = 0;
                var errors = new List<string>();
                var lineNumber = 0;

                foreach (var line in nonEmptyLines)
                {
                    lineNumber++;
                    try
                    {
                        // Create fresh scope for each import to avoid EF tracking conflicts
                        using var lineScope = App.Services.CreateScope();
                        var lineImportService = lineScope.ServiceProvider.GetRequiredService<IProjectPlanImportService>();
                        
                        var importResult = await lineImportService.ImportAsync(line);
                        if (importResult.Success)
                        {
                            projectsImported++;
                            totalTasksCreated += importResult.TasksCreated;
                            totalTasksUpdated += importResult.TasksUpdated;
                        }
                        else
                        {
                            projectsFailed++;
                            errors.Add($"Line {lineNumber}: {importResult.Message}");
                        }
                    }
                    catch (Exception ex)
                    {
                        projectsFailed++;
                        errors.Add($"Line {lineNumber}: {ex.Message}");
                    }
                }

                // Show batch results
                if (projectsImported > 0)
                {
                    var message = $"✅ Batch Import Completed!\n\n" +
                                  $"Projects: {projectsImported} imported";

                    if (projectsFailed > 0)
                    {
                        message += $", {projectsFailed} failed";
                    }

                    message += $"\nTasks: {totalTasksCreated} created, {totalTasksUpdated} updated";

                    if (errors.Any())
                    {
                        message += $"\n\n⚠️ Errors:\n{string.Join("\n", errors.Take(5))}";
                        if (errors.Count > 5)
                        {
                            message += $"\n... and {errors.Count - 5} more errors";
                        }
                    }

                    ShowResult(message, true);
                }
                else
                {
                    var errorMessage = $"❌ Batch Import Failed:\nAll {projectsFailed} projects failed.";
                    
                    if (errors.Any())
                    {
                        errorMessage += $"\n\n⚠️ Errors:\n{string.Join("\n", errors.Take(10))}";
                        if (errors.Count > 10)
                        {
                            errorMessage += $"\n... and {errors.Count - 10} more errors";
                        }
                    }
                    
                    ShowResult(errorMessage, false);
                }
            }
            else
            {
                // Single import
                var result = await importService.ImportAsync(JsonInput);

                if (result.Success)
                {
                    ShowResult($"✅ Import Successful!\n\n{result.Message}", true);
                }
                else
                {
                    ShowResult($"❌ Import Failed:\n{result.Message}", false);
                }
            }
        }
        catch (Exception ex)
        {
            ShowResult($"❌ Import Failed:\n{ex.Message}", false);
        }
        finally
        {
            IsImporting = false;
        }
    }

    private void Clear()
    {
        JsonInput = "";
        RunNatForAllTasks = false;
        ResultMessage = "";
        ResultVisibility = Visibility.Collapsed;
    }

    private void ShowResult(string message, bool success)
    {
        ResultMessage = message;
        ResultVisibility = Visibility.Visible;
    }
}
