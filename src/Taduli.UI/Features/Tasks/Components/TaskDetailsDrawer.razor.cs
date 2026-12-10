using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;

namespace Taduli.UI.Features.Tasks.Components;

public sealed partial class TaskDetailsDrawer
{
    private static readonly string[] _listNames =
        ["Tasks", "Work", "Personal", "Shopping"];

    private bool _isAddingStep;
    private string _newStepTitle = string.Empty;

    [Parameter]
    [EditorRequired]
    public TaskListItem Item { get; set; } =
        new(0, string.Empty, string.Empty, string.Empty);

    [Parameter]
    public EventCallback<TaskListItem> OnTaskChanged { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public EventCallback<int> OnDelete { get; set; }

    private string StatusLabel => Item.IsCompleted ? "Completed" : "Open";

    private string CompletionButtonLabel =>
        Item.IsCompleted ? "Mark incomplete" : "Mark complete";

    private string ImportanceButtonClass =>
        Item.IsImportant
            ? "task-importance-button is-important"
            : "task-importance-button";

    private string ImportanceAriaLabel =>
        Item.IsImportant
            ? $"Remove {Item.Title} from important"
            : $"Mark {Item.Title} important";

    private Icon ImportanceIcon =>
        Item.IsImportant
            ? new Icons.Filled.Size20.Star()
            : new Icons.Regular.Size20.Star();

    private Task CloseAsync() => OnClose.InvokeAsync();

    private Task DeleteAsync() => OnDelete.InvokeAsync(Item.Id);

    private Task ToggleImportanceAsync() =>
        OnTaskChanged.InvokeAsync(Item with { IsImportant = !Item.IsImportant });

    private Task ToggleCompletionAsync() =>
        OnTaskChanged.InvokeAsync(Item with { IsCompleted = !Item.IsCompleted });

    private Task UpdateTitleAsync(string title) =>
        OnTaskChanged.InvokeAsync(Item with { Title = title });

    private Task UpdateListAsync(string listName) =>
        OnTaskChanged.InvokeAsync(Item with { ListName = listName });

    private Task UpdateDueDateAsync(string dueLabel) =>
        OnTaskChanged.InvokeAsync(Item with { DueLabel = dueLabel });

    private Task UpdateNotesAsync(string notes) =>
        OnTaskChanged.InvokeAsync(Item with { Notes = notes });

    private Task UpdateStepCompletionAsync(int stepId, bool isCompleted) =>
        OnTaskChanged.InvokeAsync(
            Item.UpdateStep(
                stepId,
                step => step with { IsCompleted = isCompleted }));

    private Task UpdateStepTitleAsync(int stepId, string title) =>
        OnTaskChanged.InvokeAsync(
            Item.UpdateStep(
                stepId,
                step => step with { Title = title }));

    private void StartAddStep()
    {
        _newStepTitle = string.Empty;
        _isAddingStep = true;
    }

    private void CancelAddStep()
    {
        _newStepTitle = string.Empty;
        _isAddingStep = false;
    }

    private async Task AddStepAsync()
    {
        if (string.IsNullOrWhiteSpace(_newStepTitle))
        {
            return;
        }

        var updatedTask = Item.AddStep(_newStepTitle);
        CancelAddStep();
        await OnTaskChanged.InvokeAsync(updatedTask);
    }

    private async Task HandleNewStepKeyDownAsync(KeyboardEventArgs args)
    {
        if (args.IsComposing)
        {
            return;
        }

        if (string.Equals(args.Key, "Escape", StringComparison.Ordinal))
        {
            CancelAddStep();
        }
        else if (string.Equals(args.Key, "Enter", StringComparison.Ordinal))
        {
            await AddStepAsync();
        }
    }

    private async Task HandleKeyDownAsync(KeyboardEventArgs args)
    {
        if (string.Equals(args.Key, "Escape", StringComparison.Ordinal))
        {
            await CloseAsync();
        }
    }
}
