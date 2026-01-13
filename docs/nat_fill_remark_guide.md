# NAT Fill Remark - Implementation Guide

## Overview
This guide shows how to add the "Fill Remark" button to the Task Editor Dialog, which uses NAT (NeMo Agent Toolkit) to AI-generate task remarks.

## Step 1: Update TaskEditorDialog.xaml

Find the Remark section (around line 130-140) and replace it with:

```xml
<!-- Remark (NAT-generated) with Fill Button -->
<TextBlock Text="Remark (AI-generated)" FontSize="13" Foreground="#7F8C8D" Margin="0,0,0,5"/>
<Grid Margin="0,0,0,15">
    <Grid.ColumnDefinitions>
        <ColumnDefinition Width="*"/>
        <ColumnDefinition Width="10"/>
        <ColumnDefinition Width="Auto"/>
    </Grid.ColumnDefinitions>
    
    <TextBox x:Name="RemarkTextBox" 
             Grid.Column="0"
             FontSize="14" 
             Padding="10" 
             Height="60"
             TextWrapping="Wrap"
             AcceptsReturn="True"
             VerticalScrollBarVisibility="Auto"
             Background="#FFF9E6"/>
    
    <Button x:Name="FillRemarkButton"
            Grid.Column="2"
            Content="🤖 Fill"
            Click="FillRemarkButton_Click"
            Style="{StaticResource SecondaryButtonStyle}"
            Padding="12,8"
            VerticalAlignment="Top"
            ToolTip="Use AI to generate a remark"/>
</Grid>
```

## Step 2: Add using statements to TaskEditorDialog.xaml.cs

Add at the top of the file:

```csharp
using System.Text.Json;
using CRAON.ProjectCommander.Core.Contracts;
```

## Step 3: Add FillRemarkButton_Click handler

Add this method to the TaskEditorDialog class:

```csharp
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
        var response = await natClient.GenerateAsync<NatTaskRemarkV1>(payload);

        if (response?.Data != null)
        {
            // Apply next_actions
            if (response.Data.NextActions != null && response.Data.NextActions.Any())
            {
                foreach (var action in response.Data.NextActions)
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
                NatRunId = Guid.NewGuid().ToString(),
                EntityType = "task",
                EntityId = TaskIdTextBox.Text,
                RequestJson = JsonSerializer.Serialize(payload),
                ResponseJson = JsonSerializer.Serialize(response),
                Schema = "craon.task.v1",
                Confidence = response.Data.Confidence,
                CreatedAt = DateTime.UtcNow.ToString("o")
            };
            context.NatRuns.Add(natRun);
            await context.SaveChangesAsync();

            MessageBox.Show(
                $"Remark generated successfully!\nConfidence: {response.Data.Confidence:P0}",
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
```

## Features Implemented

✅ Fill Remark button in task editor  
✅ NAT availability check  
✅ craon.task.v1 payload construction  
✅ Call to NAT /generate endpoint  
✅ Parse and apply next_actions  
✅ Log NAT runs to database  
✅ Display confidence score  
✅ Error handling and user feedback  
✅ Loading state (button shows "⏳ Generating...")  

## Testing

1. **Without NAT running**: Should show "NAT Unavailable" warning
2. **With NAT running**: Should generate remark and show confidence score
3. **Missing title/notes**: Should show validation message
