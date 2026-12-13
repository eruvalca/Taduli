using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;

namespace Taduli.UI.Features.Tasks.Components;

public sealed partial class TaskRow
{
    [Parameter]
    [EditorRequired]
    public TaskListItem Item { get; set; } = new(0, string.Empty, string.Empty, string.Empty);

    [Parameter]
    public string? DisplayDueLabel { get; set; }

    [Parameter]
    public EventCallback<int> OnToggleCompleted { get; set; }

    [Parameter]
    public EventCallback<int> OnReopen { get; set; }

    [Parameter]
    public EventCallback<int> OnToggleImportant { get; set; }

    [Parameter]
    public EventCallback<int> OnOpen { get; set; }

    private string TaskRowClass => Item.IsCompleted ? "task-row is-completed" : "task-row";

    private string OpenAriaLabel => $"Open details for {Item.Title}";

    private string CompletionAriaLabel =>
        Item.IsCompleted
            ? $"Mark {Item.Title} incomplete"
            : $"Mark {Item.Title} complete";

    private string ImportanceAriaLabel =>
        Item.IsImportant
            ? $"Remove {Item.Title} from important"
            : $"Mark {Item.Title} important";

    private string ImportanceClass =>
        Item.IsImportant ? "importance-button is-important" : "importance-button";

    private Icon ImportanceIcon =>
        Item.IsImportant
            ? new Icons.Filled.Size20.Star()
            : new Icons.Regular.Size20.Star();

    private Task NotifyCompletionAsync() => OnToggleCompleted.InvokeAsync(Item.Id);

    private Task NotifyReopenAsync() =>
        OnReopen.HasDelegate
            ? OnReopen.InvokeAsync(Item.Id)
            : NotifyCompletionAsync();

    private Task NotifyImportanceAsync() => OnToggleImportant.InvokeAsync(Item.Id);

    private Task NotifyOpenAsync() => OnOpen.InvokeAsync(Item.Id);
}
