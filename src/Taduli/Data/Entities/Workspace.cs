namespace Taduli.Data.Entities;

internal sealed class Workspace
{
    public Guid Id { get; set; }

    public required string OwnerUserId { get; set; }

    public required string TimeZoneId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public ICollection<TaskList> Lists { get; } = [];
}
