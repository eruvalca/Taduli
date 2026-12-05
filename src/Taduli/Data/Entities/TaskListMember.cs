namespace Taduli.Data.Entities;

internal sealed class TaskListMember
{
    public Guid TaskListId { get; set; }

    public required string UserId { get; set; }

    public TaskListRole Role { get; set; }

    public int Position { get; set; }

    public DateTimeOffset AddedAtUtc { get; set; }

    public required TaskList TaskList { get; set; }
}
