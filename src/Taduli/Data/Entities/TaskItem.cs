namespace Taduli.Data.Entities;

internal sealed class TaskItem
{
    public Guid Id { get; set; }

    public Guid TaskListId { get; set; }

    public Guid ClientOperationId { get; set; }

    public required string Title { get; set; }

    public string? Notes { get; set; }

    public DateOnly? DueOn { get; set; }

    public TimeOnly? DueTime { get; set; }

    public string? DueTimeZoneId { get; set; }

    public int Position { get; set; }

    public required string CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public DateTimeOffset? DeletedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public required TaskList TaskList { get; set; }

    public ICollection<TaskStep> Steps { get; } = [];

    public ICollection<TaskUserState> UserStates { get; } = [];

    public ICollection<MyDayEntry> MyDayEntries { get; } = [];
}
