using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Taduli.Data.Entities;

namespace Taduli.Data.Configurations;

internal sealed class MyDayEntryConfiguration : IEntityTypeConfiguration<MyDayEntry>
{
    public void Configure(EntityTypeBuilder<MyDayEntry> builder)
    {
        builder.ToTable("MyDayEntries");
        builder.HasKey(static entry => new { entry.TaskItemId, entry.UserId, entry.LocalDate });
        builder.Property(static entry => entry.UserId).HasMaxLength(450);
        builder.Property(static entry => entry.AddedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(static entry => new { entry.UserId, entry.LocalDate, entry.Position });
        builder.HasQueryFilter(static entry => entry.TaskItem.DeletedAtUtc == null);

        builder.HasOne(static entry => entry.TaskItem)
            .WithMany(static task => task.MyDayEntries)
            .HasForeignKey(static entry => entry.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(static entry => entry.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
