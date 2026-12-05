using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Taduli.Data.Entities;

namespace Taduli.Data.Configurations;

internal sealed class TaskStepConfiguration : IEntityTypeConfiguration<TaskStep>
{
    public void Configure(EntityTypeBuilder<TaskStep> builder)
    {
        builder.ToTable("TaskSteps");
        builder.HasKey(static step => step.Id);
        builder.Property(static step => step.Title).HasMaxLength(500);

        builder.HasIndex(static step => new { step.TaskItemId, step.Position });
        builder.HasQueryFilter(static step => step.TaskItem.DeletedAtUtc == null);

        builder.HasOne(static step => step.TaskItem)
            .WithMany(static task => task.Steps)
            .HasForeignKey(static step => step.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
