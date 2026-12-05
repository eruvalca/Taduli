using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Taduli.Data.Entities;

namespace Taduli.Data.Configurations;

internal sealed class TaskUserStateConfiguration : IEntityTypeConfiguration<TaskUserState>
{
    public void Configure(EntityTypeBuilder<TaskUserState> builder)
    {
        builder.ToTable("TaskUserStates");
        builder.HasKey(static state => new { state.TaskItemId, state.UserId });
        builder.Property(static state => state.UserId).HasMaxLength(450);

        builder.HasIndex(static state => new { state.UserId, state.IsImportant });
        builder.HasQueryFilter(static state => state.TaskItem.DeletedAtUtc == null);

        builder.HasOne(static state => state.TaskItem)
            .WithMany(static task => task.UserStates)
            .HasForeignKey(static state => state.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(static state => state.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
