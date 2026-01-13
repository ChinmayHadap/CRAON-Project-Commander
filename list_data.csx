using System;
using System.IO;
using Microsoft.Data.Sqlite;

var dbPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "CRAON.ProjectCommander",
    "projectcommander.db"
);

if (!File.Exists(dbPath))
{
    Console.WriteLine($"Database not found at: {dbPath}");
    return;
}

using var connection = new SqliteConnection($"Data Source={dbPath}");
connection.Open();

// Get Projects
Console.WriteLine("========================================");
Console.WriteLine("PROJECTS");
Console.WriteLine("========================================\n");

using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = "SELECT ProjectId, Name, Client, Priority, Status FROM projects ORDER BY CreatedAt";
    using var reader = cmd.ExecuteReader();
    
    if (!reader.HasRows)
    {
        Console.WriteLine("No projects found.\n");
    }
    else
    {
        while (reader.Read())
        {
            Console.WriteLine($"ID: {reader["ProjectId"]}");
            Console.WriteLine($"Name: {reader["Name"]}");
            Console.WriteLine($"Client: {reader["Client"]}");
            Console.WriteLine($"Priority: {reader["Priority"]}");
            Console.WriteLine($"Status: {reader["Status"]}");
            Console.WriteLine();
        }
    }
}

// Get Tasks
Console.WriteLine("========================================");
Console.WriteLine("TASKS");
Console.WriteLine("========================================\n");

using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = @"
        SELECT TaskId, ProjectId, ParentTaskId, Title, Status, Priority 
        FROM tasks 
        ORDER BY ProjectId, SortOrder";
    using var reader = cmd.ExecuteReader();
    
    if (!reader.HasRows)
    {
        Console.WriteLine("No tasks found.\n");
    }
    else
    {
        while (reader.Read())
        {
            var parentId = reader["ParentTaskId"] is DBNull ? "" : $" (Parent: {reader["ParentTaskId"]})";
            Console.WriteLine($"ID: {reader["TaskId"]}{parentId}");
            Console.WriteLine($"Project: {reader["ProjectId"]}");
            Console.WriteLine($"Title: {reader["Title"]}");
            Console.WriteLine($"Status: {reader["Status"]}");
            Console.WriteLine($"Priority: {reader["Priority"]}");
            Console.WriteLine();
        }
    }
}

// Get Counts
Console.WriteLine("========================================");
Console.WriteLine("SUMMARY");
Console.WriteLine("========================================\n");

using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = "SELECT COUNT(*) FROM projects";
    var projectCount = (long)cmd.ExecuteScalar()!;
    Console.WriteLine($"Total Projects: {projectCount}");
}

using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = "SELECT COUNT(*) FROM tasks";
    var taskCount = (long)cmd.ExecuteScalar()!;
    Console.WriteLine($"Total Tasks: {taskCount}");
}

using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = "SELECT COUNT(*) FROM tasks WHERE ParentTaskId IS NULL";
    var mainTasks = (long)cmd.ExecuteScalar()!;
    Console.WriteLine($"Main Tasks: {mainTasks}");
}

using (var cmd = connection.CreateCommand())
{
    cmd.CommandText = "SELECT COUNT(*) FROM tasks WHERE ParentTaskId IS NOT NULL";
    var subtasks = (long)cmd.ExecuteScalar()!;
    Console.WriteLine($"Subtasks: {subtasks}");
}
