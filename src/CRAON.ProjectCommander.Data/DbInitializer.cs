using Microsoft.EntityFrameworkCore;
using CRAON.ProjectCommander.Core.Models;

namespace CRAON.ProjectCommander.Data;

public class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        // Ensure database is created
        await context.Database.EnsureCreatedAsync();

        // Seed id_sequences if empty
        if (!await context.IdSequences.AnyAsync())
        {
            context.IdSequences.AddRange(
                new IdSequence { Key = "PROJECT", NextValue = 1 },
                new IdSequence { Key = "TASK", NextValue = 1 },
                new IdSequence { Key = "ACTIVITY", NextValue = 1 }
            );
        }

        // Seed default settings if empty
        if (!await context.Settings.AnyAsync())
        {
            context.Settings.AddRange(
                new Setting { Key = "nat.enabled", Value = "false" },
                new Setting { Key = "nat.base_url", Value = "http://localhost:8000" },
                new Setting { Key = "nat.auto_fill_remark", Value = "false" },
                new Setting { Key = "github.sync_interval_minutes", Value = "5" }
            );
        }

        // Seed initial schema version
        if (!await context.SchemaVersions.AnyAsync())
        {
            context.SchemaVersions.Add(new SchemaVersion
            {
                Version = 1,
                AppliedAt = DateTime.UtcNow.ToString("o"),
                Description = "Initial schema version"
            });
        }

        await context.SaveChangesAsync();
    }
}
