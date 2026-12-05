namespace Taduli.Data.Entities;

internal sealed class MyDayEntry
{
    public Guid TaskItemId { get; set; }

    public required string UserId { get; set; }

    public DateOnly LocalDate { get; set; }

    public int Position { get; set; }

    public DateTimeOffset AddedAtUtc { get; set; }

    public required TaskItem TaskItem { get; set; }
}
