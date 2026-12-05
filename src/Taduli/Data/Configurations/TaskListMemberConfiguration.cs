using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Taduli.Data.Entities;

namespace Taduli.Data.Configurations;

internal sealed class TaskListMemberConfiguration : IEntityTypeConfiguration<TaskListMember>
{
    public void Configure(EntityTypeBuilder<TaskListMember> builder)
    {
        builder.ToTable("TaskListMembers");
        builder.HasKey(static member => new { member.TaskListId, member.UserId });
        builder.Property(static member => member.UserId).HasMaxLength(450);
        builder.Property(static member => member.AddedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(static member => new { member.UserId, member.Position });
        builder.HasIndex(static member => new { member.TaskListId, member.Role });

        builder.HasOne(static member => member.TaskList)
            .WithMany(static list => list.Members)
            .HasForeignKey(static member => member.TaskListId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(static member => member.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
