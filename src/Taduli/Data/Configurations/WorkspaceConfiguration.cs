using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Taduli.Data.Entities;

namespace Taduli.Data.Configurations;

internal sealed class WorkspaceConfiguration : IEntityTypeConfiguration<Workspace>
{
    public void Configure(EntityTypeBuilder<Workspace> builder)
    {
        builder.ToTable("Workspaces");
        builder.HasKey(static workspace => workspace.Id);
        builder.Property(static workspace => workspace.OwnerUserId).HasMaxLength(450);
        builder.Property(static workspace => workspace.TimeZoneId).HasMaxLength(100);
        builder.Property(static workspace => workspace.CreatedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasIndex(static workspace => workspace.OwnerUserId).IsUnique();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(static workspace => workspace.OwnerUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
