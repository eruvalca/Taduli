using Microsoft.AspNetCore.Components;

namespace Taduli.UI.Features.Tasks.Components;

public sealed partial class TaskList
{
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<TaskListItem> Items { get; set; } = [];

    [Parameter]
    public string EmptyText { get; set; } = "No tasks yet.";

    [Parameter]
    public Func<TaskListItem, string?>? DueLabelSelector { get; set; }

    [Parameter]
    public EventCallback<int> OnToggleCompleted { get; set; }

    [Parameter]
    public EventCallback<int> OnReopen { get; set; }

    [Parameter]
    public EventCallback<int> OnToggleImportant { get; set; }

    [Parameter]
    public EventCallback<int> OnOpen { get; set; }

    private string? GetDisplayDueLabel(TaskListItem item) =>
        DueLabelSelector?.Invoke(item) ?? item.DueLabel;
}
