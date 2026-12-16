using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using Taduli.SharedKernel.Workspaces;
using Taduli.UI.Features.Lists.Components;
using Taduli.UI.Features.Tasks;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;

namespace Taduli.UI.Features.Lists.Pages;

public sealed partial class Lists(
    ListCatalog listCatalog,
    NavigationManager navigationManager,
    IWorkspaceDataService workspaceDataService) : IDisposable
{
    private bool _createOpenedFromRoute;
    private bool _isAddingTask;
    private bool _isSavingTask;
    private int? _selectedTaskId;
    private bool _showCompleted;
    private bool _showCreateDialog;
    private bool _showDeleteDialog;
    private bool _showRenameDialog;
    private bool _showTaskAddedFeedback;
    private bool _restoreListOptionsFocus;
    private bool _restoreTaskHeadingFocus;
    private string? _taskSaveError;
    private ElementReference _taskHeadingElement;
    private ListOptionsMenu? _listOptionsMenu;

    [Parameter]
    public string? ListName { get; set; }

    private ListSummary? SelectedList =>
        IsCreateRoute ? null : listCatalog.FindByRouteName(ListName);

    private bool IsCreateRoute =>
        ListName?.Equals("new", StringComparison.OrdinalIgnoreCase) is true;

    private bool HasUnknownListRoute =>
        !string.IsNullOrWhiteSpace(ListName) && !IsCreateRoute && SelectedList is null;

    private IReadOnlyList<string> AvailableListNames =>
        listCatalog.Lists.Select(static list => list.Name).ToArray();

    private List<TaskListItem> CurrentTasks =>
        SelectedList is null ? [] : listCatalog.GetTasks(SelectedList.Id).ToList();

    private List<TaskListItem> OpenTasks =>
        CurrentTasks.Where(static task => !task.IsCompleted).ToList();

    private List<TaskListItem> CompletedTasks =>
        CurrentTasks.Where(static task => task.IsCompleted).ToList();

    private TaskListItem? SelectedTask =>
        CurrentTasks.FirstOrDefault(task => task.Id == _selectedTaskId);

    private string OpenTasksEmptyText =>
        CurrentTasks.Count is 0
            ? "No tasks yet. Add the first task to this list."
            : "All tasks complete.";

    private string PageTitleText =>
        SelectedList?.Name ?? (IsCreateRoute ? "Create list" : "Lists");

    private string ListDescription =>
        SelectedList?.RouteName switch
        {
            "tasks" => "Everyday tasks in one place.",
            "work" => "Keep work moving forward.",
            "personal" => "Make room for the things that matter.",
            "shopping" => "Groceries and things to pick up.",
            _ => "Organize related tasks in one focused list.",
        };

    private Icon ListIcon =>
        SelectedList?.RouteName switch
        {
            "work" => new Icons.Regular.Size20.Briefcase(),
            "personal" or "shopping" => new Icons.Regular.Size20.Person(),
            _ => new Icons.Regular.Size20.TaskListLtr(),
        };

    protected override async Task OnInitializedAsync()
    {
        listCatalog.Changed += HandleListsChanged;
        await listCatalog.InitializeAsync(
            workspaceDataService,
            CancellationToken.None);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_restoreListOptionsFocus
            && !_showRenameDialog
            && !_showDeleteDialog)
        {
            _restoreListOptionsFocus = false;
            if (_listOptionsMenu is not null)
            {
                await _listOptionsMenu.FocusTriggerAsync();
            }
        }

        if (_restoreTaskHeadingFocus)
        {
            _restoreTaskHeadingFocus = false;
            await _taskHeadingElement.FocusAsync();
        }
    }

    protected override void OnParametersSet()
    {
        if (IsCreateRoute)
        {
            _createOpenedFromRoute = true;
            _showCreateDialog = true;
        }
    }

    private void OpenCreateDialog()
    {
        _createOpenedFromRoute = false;
        _showCreateDialog = true;
    }

    private Task CompleteCreateAsync(ListSummary list)
    {
        _showCreateDialog = false;
        _createOpenedFromRoute = false;
        navigationManager.NavigateTo(list.Href);
        return Task.CompletedTask;
    }

    private async Task CancelCreateAsync()
    {
        _showCreateDialog = false;
        if (_createOpenedFromRoute)
        {
            navigationManager.NavigateTo("/lists");
        }

        _createOpenedFromRoute = false;
        await InvokeAsync(StateHasChanged);
    }

    private void OpenRenameDialog(bool restoreListOptionsFocus)
    {
        _restoreListOptionsFocus = restoreListOptionsFocus;
        _showRenameDialog = true;
    }

    private Task CompleteRenameAsync(ListSummary list)
    {
        _restoreListOptionsFocus = false;
        _showRenameDialog = false;
        navigationManager.NavigateTo(list.Href);
        return Task.CompletedTask;
    }

    private async Task CancelRenameAsync()
    {
        _showRenameDialog = false;
        await InvokeAsync(StateHasChanged);
    }

    private void OpenDeleteDialog(bool restoreListOptionsFocus)
    {
        _restoreListOptionsFocus = restoreListOptionsFocus;
        _showDeleteDialog = true;
    }

    private Task CompleteDeleteAsync(ListSummary list)
    {
        _restoreListOptionsFocus = false;
        _showDeleteDialog = false;
        navigationManager.NavigateTo("/lists");
        return Task.CompletedTask;
    }

    private async Task CancelDeleteAsync()
    {
        _showDeleteDialog = false;
        await InvokeAsync(StateHasChanged);
    }

    private async Task ToggleTaskCompletionAsync(int taskId)
    {
        if (SelectedTask is null)
        {
            _restoreTaskHeadingFocus = true;
        }

        var task = listCatalog.FindTask(taskId);
        if (task is not null)
        {
            await listCatalog.UpdateTaskAsync(
                task with { IsCompleted = !task.IsCompleted },
                CancellationToken.None);
        }
    }

    private async Task ToggleTaskImportanceAsync(int taskId)
    {
        var task = listCatalog.FindTask(taskId);
        if (task is not null)
        {
            await listCatalog.UpdateTaskAsync(
                task with { IsImportant = !task.IsImportant },
                CancellationToken.None);
        }
    }

    private void OpenTask(int taskId) => _selectedTaskId = taskId;

    private void CloseTask() => _selectedTaskId = null;

    private Task<bool> UpdateTaskAsync(TaskListItem task) =>
        listCatalog.UpdateTaskAsync(task, CancellationToken.None);

    private async Task DeleteTaskAsync()
    {
        if (_selectedTaskId is not null)
        {
            await listCatalog.DeleteTaskAsync(
                _selectedTaskId.Value,
                CancellationToken.None);
            _selectedTaskId = null;
        }
    }

    private void ToggleCompleted() => _showCompleted = !_showCompleted;

    private void StartAddTask()
    {
        _taskSaveError = null;
        _showTaskAddedFeedback = false;
        _isAddingTask = true;
    }

    private void CancelAddTask()
    {
        if (_isSavingTask)
        {
            return;
        }

        _taskSaveError = null;
        _isAddingTask = false;
    }

    private async Task AddTaskAsync(string title)
    {
        if (_isSavingTask || SelectedList is null)
        {
            return;
        }

        _isSavingTask = true;
        _taskSaveError = null;
        try
        {
            await Task.Yield();
            var task = await listCatalog.CreateTaskAsync(
                SelectedList.Id,
                title,
                addToMyDay: false,
                CancellationToken.None);
            _showTaskAddedFeedback = task is not null;
            _isAddingTask = task is null;
            if (task is null)
            {
                _taskSaveError = "The task could not be added.";
            }
        }
        catch (WorkspacePersistenceException)
        {
            _showTaskAddedFeedback = false;
            _isAddingTask = true;
            _taskSaveError = "The task could not be added.";
        }
        finally
        {
            _isSavingTask = false;
        }
    }

    private void HandleListsChanged(object? sender, EventArgs eventArgs) =>
        StateHasChanged();

    public void Dispose()
    {
        listCatalog.Changed -= HandleListsChanged;
    }
}
