using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Taduli.Data.Entities;

namespace Taduli.Data.Configurations;

internal sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("TaskItems");
        builder.HasKey(static task => task.Id);
        builder.Property(static task => task.Title).HasMaxLength(500);
        builder.Property(static task => task.Notes);
        builder.Property(static task => task.DueTimeZoneId).HasMaxLength(100);
        builder.Property(static task => task.CreatedByUserId).HasMaxLength(450);
        builder.Property(static task => task.CreatedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(static task => task.UpdatedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(static task => task.RowVersion)
            .IsRowVersion();

        builder.HasIndex(static task => new { task.CreatedByUserId, task.ClientOperationId }).IsUnique();
        builder.HasIndex(static task => new { task.TaskListId, task.Position });
        builder.HasIndex(static task => new { task.TaskListId, task.CompletedAtUtc });
        builder.HasIndex(static task => new { task.TaskListId, task.DueOn });
        builder.HasIndex(static task => task.DeletedAtUtc);
        builder.ToTable(
            static table => table.HasCheckConstraint(
                "CK_TaskItems_DueTime",
                "[DueTime] IS NULL OR ([DueOn] IS NOT NULL AND [DueTimeZoneId] IS NOT NULL)"));

        builder.HasQueryFilter(static task => task.DeletedAtUtc == null);

        builder.HasOne(static task => task.TaskList)
            .WithMany(static list => list.Tasks)
            .HasForeignKey(static task => task.TaskListId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(static task => task.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
