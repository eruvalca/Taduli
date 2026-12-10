namespace Taduli.UI.Features.Tasks;

public sealed record class TaskListItem(
    int Id,
    string Title,
    string ListName,
    string DueLabel,
    bool IsCompleted = false,
    bool IsImportant = false);
