namespace Taduli.Data.Entities;

internal sealed class TaskUserState
{
    public Guid TaskItemId { get; set; }

    public required string UserId { get; set; }

    public bool IsImportant { get; set; }

    public required TaskItem TaskItem { get; set; }
}
