using Microsoft.EntityFrameworkCore;
using CRAON.ProjectCommander.Core.Models;

namespace CRAON.ProjectCommander.Data;

public class AppDbContext : DbContext
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<TaskActivity> TaskActivities => Set<TaskActivity>();
    public DbSet<NatRun> NatRuns => Set<NatRun>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<IdSequence> IdSequences => Set<IdSequence>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Primary keys
        modelBuilder.Entity<Project>().HasKey(x => x.ProjectId);
        modelBuilder.Entity<TaskItem>().HasKey(x => x.TaskId);
        modelBuilder.Entity<TaskActivity>().HasKey(x => x.ActivityId);
        modelBuilder.Entity<NatRun>().HasKey(x => x.NatRunId);
        modelBuilder.Entity<Setting>().HasKey(x => x.Key);
        modelBuilder.Entity<IdSequence>().HasKey(x => x.Key);

        // Indexes for performance
        modelBuilder.Entity<TaskItem>()
            .HasIndex(x => new { x.ProjectId, x.SortOrder });

        modelBuilder.Entity<TaskItem>()
            .HasIndex(x => x.Status);

        modelBuilder.Entity<TaskActivity>()
            .HasIndex(x => x.TaskId);

        base.OnModelCreating(modelBuilder);
    }
}
