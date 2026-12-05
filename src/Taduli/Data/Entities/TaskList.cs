namespace Taduli.Data.Entities;

internal sealed class TaskList
{
    public Guid Id { get; set; }

    public Guid WorkspaceId { get; set; }

    public required string Name { get; set; }

    public string? Description { get; set; }

    public bool IsDefault { get; set; }

    public required string CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public required Workspace Workspace { get; set; }

    public ICollection<TaskListMember> Members { get; } = [];

    public ICollection<TaskItem> Tasks { get; } = [];
}
