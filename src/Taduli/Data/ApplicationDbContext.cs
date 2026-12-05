using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Taduli.Data.Configurations;
using Taduli.Data.Entities;

namespace Taduli.Data;

internal sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Workspace> Workspaces => Set<Workspace>();

    public DbSet<TaskList> TaskLists => Set<TaskList>();

    public DbSet<TaskListMember> TaskListMembers => Set<TaskListMember>();

    public DbSet<TaskItem> TaskItems => Set<TaskItem>();

    public DbSet<TaskStep> TaskSteps => Set<TaskStep>();

    public DbSet<TaskUserState> TaskUserStates => Set<TaskUserState>();

    public DbSet<MyDayEntry> MyDayEntries => Set<MyDayEntry>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfiguration(new ApplicationUserConfiguration());
        builder.ApplyConfiguration(new WorkspaceConfiguration());
        builder.ApplyConfiguration(new TaskListConfiguration());
        builder.ApplyConfiguration(new TaskListMemberConfiguration());
        builder.ApplyConfiguration(new TaskItemConfiguration());
        builder.ApplyConfiguration(new TaskStepConfiguration());
        builder.ApplyConfiguration(new TaskUserStateConfiguration());
        builder.ApplyConfiguration(new MyDayEntryConfiguration());
    }
}
