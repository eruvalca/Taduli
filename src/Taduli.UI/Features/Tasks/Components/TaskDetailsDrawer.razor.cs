using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;

namespace Taduli.UI.Features.Tasks.Components;

public sealed partial class TaskDetailsDrawer(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private readonly TaskDetailsDrawerInterop _interop = new(jsRuntime);
    private readonly Dictionary<int, string> _stepTitles = [];
    private ElementReference _drawerElement;
    private bool _isAddingStep;
    private bool _restoreFocusToCompletion;
    private string _newStepTitle = string.Empty;
    private string _taskTitle = string.Empty;

    [Parameter]
    [EditorRequired]
    public TaskListItem Item { get; set; } =
        new(0, string.Empty, string.Empty, string.Empty);

    [Parameter]
    public EventCallback<TaskListItem> OnTaskChanged { get; set; }

    [Parameter]
    public bool IsInMyDay { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public IReadOnlyList<string> ListNames { get; set; } =
        ["Tasks", "Work", "Personal", "Shopping"];

    [Parameter]
    public EventCallback<int> OnDelete { get; set; }

    [Parameter]
    public bool ShowUndo { get; set; }

    [Parameter]
    public string UndoFeedbackTitle { get; set; } = string.Empty;

    [Parameter]
    public string UndoTaskTitle { get; set; } = string.Empty;

    [Parameter]
    public EventCallback OnUndo { get; set; }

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

    protected override void OnParametersSet()
    {
        _taskTitle = Item.Title;
        _stepTitles.Clear();
        foreach (var step in Item.TaskSteps)
        {
            _stepTitles[step.Id] = step.Title;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await _interop.InitializeAsync(_drawerElement);
        }
        else if (_restoreFocusToCompletion)
        {
            _restoreFocusToCompletion = false;
            await _interop.FocusCompletionAsync(_drawerElement);
        }
    }

    private Task CloseAsync() => OnClose.InvokeAsync();

    private Task DeleteAsync() => OnDelete.InvokeAsync(Item.Id);

    private async Task UndoAsync()
    {
        _restoreFocusToCompletion = true;
        await OnUndo.InvokeAsync();
    }

    private Task ToggleImportanceAsync() =>
        OnTaskChanged.InvokeAsync(Item with { IsImportant = !Item.IsImportant });

    private async Task ToggleCompletionAsync()
    {
        _restoreFocusToCompletion = true;
        await OnTaskChanged.InvokeAsync(
            Item with { IsCompleted = !Item.IsCompleted });
    }

    private Task UpdateTitleAsync(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            _taskTitle = Item.Title;
            return Task.CompletedTask;
        }

        _taskTitle = title;
        return OnTaskChanged.InvokeAsync(Item with { Title = title });
    }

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

    private Task UpdateStepTitleAsync(int stepId, string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            _stepTitles[stepId] = Item.TaskSteps.First(step => step.Id == stepId).Title;
            return Task.CompletedTask;
        }

        _stepTitles[stepId] = title;
        return OnTaskChanged.InvokeAsync(
            Item.UpdateStep(
                stepId,
                step => step with { Title = title }));
    }

    private static string GetStepCompletionAriaLabel(TaskStepItem step) =>
        step.IsCompleted
            ? $"Mark {step.Title} incomplete"
            : $"Mark {step.Title} complete";

    private string GetStepTitle(TaskStepItem step) =>
        _stepTitles.GetValueOrDefault(step.Id, step.Title);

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
        if (!args.IsComposing
            && string.Equals(args.Key, "Escape", StringComparison.Ordinal))
        {
            await CloseAsync();
        }
    }

    public ValueTask DisposeAsync() => _interop.DisposeAsync();

    public Task FocusCompletionAsync() =>
        _interop.FocusCompletionAsync(_drawerElement);
}
