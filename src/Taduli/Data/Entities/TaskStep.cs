namespace Taduli.Data.Entities;

internal sealed class TaskStep
{
    public Guid Id { get; set; }

    public Guid TaskItemId { get; set; }

    public required string Title { get; set; }

    public int Position { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public required TaskItem TaskItem { get; set; }
}
