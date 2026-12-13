namespace Taduli.UI.Features.Tasks;

public sealed record class TaskListGroup(
    string Title,
    IReadOnlyList<TaskListItem> Items);
