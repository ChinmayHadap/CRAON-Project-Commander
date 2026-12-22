# CRAON Project Commander

A modern WPF desktop application for managing projects and tasks with AI-powered features.

## Status (22 December 2026)

Last changed on 15 January 2026 (stronger typing, security, logging and screen improvements). No work is recorded since.

What is left to do:

- **Check that the project builds from a fresh clone.** The `build_log.txt` committed with the last change records a failed build with four errors: `ProtectedData` and `DataProtectionScope` are not found in `src/CRAON.ProjectCommander.Services/Security/EncryptionService.cs`. No project file references the `System.Security.Cryptography.ProtectedData` package, which is the usual cause.
- **No automatic build or test run** is set up.
- `build_log.txt` is build output and should not be kept in the repository.
- No task list or roadmap is kept here; `docs/CRAON_ProjectCommander_ImportPlan_vNext.md` describes the import format, not open work.

## 🎯 Features

### Core Functionality
- ✅ **Project & Task Management** - Hierarchical task organization with subtasks
- ✅ **Priority System** - P1-P4 priority levels for projects and tasks
- ✅ **Status Tracking** - Track project and task status (Planned, Active, Completed, etc.)
- ✅ **Rich Metadata** - Notes, remarks, assignees, due dates, tags, and Git references

### AI-Powered Features
- ✅ **NAT Integration** - AI-powered remark generation using local NAT sidecar
- ✅ **Smart Suggestions** - Context-aware task descriptions and notes

### GitHub Integration 🆕
- ✅ **Auto-Status Sync** - Commits automatically update task status
    - `Task Created` → `To Do`
    - `Commit with TC-xxxx` → `In Progress`
    - `Commit with "Closes TC-xxxx"` → `Done`
- ✅ **Commit Tracking** - Links tasks to specific git commits
- ✅ **Background Sync** - Periodic polling (every 5 mins) or manual sync

### Import/Export
- ✅ **JSON Import** - Full-featured JSON import with create/update/upsert modes
- ✅ **Batch Import** - Import multiple projects from JSONL files
- ✅ **JSON Export** - Export projects with complete task hierarchy
- ✅ **CSV Export** - Export to CSV for analysis and reporting
- ✅ **Flexible Schema** - Support for all project and task fields

### Advanced Features
- ✅ **Null-Safe Imports** - Automatic handling of missing task titles
- ✅ **Thread-Safe ID Generation** - Unique IDs across batch operations
- ✅ **Comprehensive Validation** - Field validation for enums, lengths, and formats

## 🚀 Quick Start

### Prerequisites
- .NET 9.0 SDK
- Windows 10/11
- (Optional) Python 3.8+ for NAT sidecar

### Running from Source

```bash
# Clone the repository
git clone https://github.com/ChinmayHadap/CRAON-Project-Commander.git
cd CRAON-Project-Commander

# Run the application
dotnet run --project src/CRAON.ProjectCommander.App/CRAON.ProjectCommander.App.csproj
```

Or simply use the provided batch file:
```bash
run.bat
```

### Building Standalone Executable

```bash
build.bat
```

The standalone executable will be created in `publish/CRAON_Project_Commander.exe`

## 📖 Documentation

- **[NAT Fill Remark Guide](docs/nat_fill_remark_guide.md)** - AI-powered remark generation
- **[Import Plan Guide](docs/gpt_prompt_for_import.md)** - JSON import instructions
- **[Export Guide](docs/export_with_tasks_guide.md)** - Export functionality
- **[How to Run](docs/how_to_run.md)** - Detailed setup instructions

## 🗂️ Project Structure

```
CRAON Project Commander/
├── src/
│   ├── CRAON.ProjectCommander.App/        # WPF Application
│   ├── CRAON.ProjectCommander.Core/       # Core models and interfaces
│   ├── CRAON.ProjectCommander.Data/       # EF Core data layer
│   └── CRAON.ProjectCommander.Services/   # Business logic
├── docs/                                   # Documentation
├── nat_sidecar/                           # AI sidecar service
├── build.bat                              # Build script
└── run.bat                                # Run script
```

## 💾 Database

The application uses SQLite for data storage. The database file is automatically created at:
```
%LOCALAPPDATA%\CRAON.ProjectCommander\projectcommander.db
```

## 🔧 Configuration

### NAT Sidecar (Optional)
To enable AI-powered remark generation:

1. Ensure Python 3.8+ is installed
2. The NAT sidecar will auto-start when the application launches
3. Configure in Settings if needed (default: http://localhost:8000)

## 📝 Import/Export Examples

### JSON Import (Single Project)
```json
{
  "schema": "craon.project_plan.v1",
  "mode": "create",
  "project": {
    "name": "My Project",
    "client": "Client Name",
    "priority": "P1",
    "status": "Active"
  },
  "tasks": [
    {
      "title": "Main Task",
      "priority": "P1",
      "status": "To Do",
      "notes": "Task details",
      "subtasks": [
        {
          "title": "Subtask 1",
          "priority": "P2",
          "status": "To Do"
        }
      ]
    }
  ]
}
```

### JSONL Batch Import
Create a `.jsonl` file with one project per line:
```jsonl
{"schema": "craon.project_plan.v1", "mode": "create", "project": {...}, "tasks": [...]}
{"schema": "craon.project_plan.v1", "mode": "create", "project": {...}, "tasks": [...]}
```

## 🛠️ Technologies

- **Framework**: .NET 9.0
- **UI**: WPF (Windows Presentation Foundation)
- **Database**: SQLite with Entity Framework Core
- **AI**: Custom NAT sidecar (Python/FastAPI)
- **Serialization**: System.Text.Json

## 📊 Supported Fields

### Project Fields
- name, client, priority (P1-P4)
- status (Planned, Active, On Hold, Completed, Cancelled)
- description, projectId

### Task Fields
- title, priority (P1-P4)
- status (To Do, In Progress, Blocked, Done)
- notes, remark, assignee, dueDate
- tags, gitBranch, gitCommit, taskId

## 🤝 Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## 📄 License

This project is licensed under the MIT License.

## 👤 Author

**Chinmay** - CRAON Solutions

## 🙏 Acknowledgments

- Built with .NET 9.0 and WPF
- AI-powered features using custom NAT integration
- Inspired by modern project management tools
