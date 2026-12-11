using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;

namespace Taduli.UI.Features.Tasks.Components;

public sealed partial class CompletedTaskList
{
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<TaskListItem> Items { get; set; } = [];

    [Parameter]
    public bool IsExpanded { get; set; }

    [Parameter]
    public EventCallback OnToggle { get; set; }

    [Parameter]
    public EventCallback<int> OnToggleCompleted { get; set; }

    [Parameter]
    public EventCallback<int> OnToggleImportant { get; set; }

    [Parameter]
    public EventCallback<int> OnOpen { get; set; }

    private string AriaExpanded => IsExpanded ? "true" : "false";

    private Icon CompletedDisclosureIcon =>
        IsExpanded
            ? new Icons.Regular.Size16.ChevronDown()
            : new Icons.Regular.Size16.ChevronRight();

    private Task NotifyToggleAsync() => OnToggle.InvokeAsync();
}
