using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Taduli.Data.Entities;

namespace Taduli.Data.Configurations;

internal sealed class TaskListConfiguration : IEntityTypeConfiguration<TaskList>
{
    public void Configure(EntityTypeBuilder<TaskList> builder)
    {
        builder.ToTable("TaskLists");
        builder.HasKey(static list => list.Id);
        builder.Property(static list => list.Name).HasMaxLength(200);
        builder.Property(static list => list.Description).HasMaxLength(1_000);
        builder.Property(static list => list.CreatedByUserId).HasMaxLength(450);
        builder.Property(static list => list.CreatedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(static list => list.UpdatedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(static list => list.RowVersion)
            .IsRowVersion();

        builder.HasIndex(static list => new { list.WorkspaceId, list.Name }).IsUnique();
        builder.HasIndex(static list => list.WorkspaceId)
            .HasFilter("[IsDefault] = CAST(1 AS bit)")
            .IsUnique();
        builder.HasIndex(static list => list.CreatedByUserId);

        builder.HasOne(static list => list.Workspace)
            .WithMany(static workspace => workspace.Lists)
            .HasForeignKey(static list => list.WorkspaceId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(static list => list.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
