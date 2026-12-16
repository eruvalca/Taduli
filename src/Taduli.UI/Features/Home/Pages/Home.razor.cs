using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Taduli.SharedKernel.Workspaces;
using Taduli.UI.Features.Home.Components;
using Taduli.UI.Features.Lists;
using Taduli.UI.Features.Tasks;

namespace Taduli.UI.Features.Home.Pages;

public sealed partial class Home(
    PersistentComponentState componentState,
    IJSRuntime jsRuntime,
    ListCatalog listCatalog,
    IWorkspaceDataService workspaceDataService) : IAsyncDisposable
{
    private const string DateLabelPersistenceKey = "Taduli.MyDay.DateLabel";

    private readonly List<TaskListItem> _tasks = [];
    private readonly List<TaskListItem> _suggestions = [];
    private readonly TaskUndoState _taskUndoState = new();
    private readonly HomeInterop _interop = new(jsRuntime);
    private PersistingComponentStateSubscription? _persistingSubscription;
    private FirstRunTaskPrompt? _firstRunPrompt;
    private ElementReference _taskHeadingElement;
    private int? _lastAddedSuggestionId;
    private int? _selectedTaskId;
    private TaskSortOrder _sortOrder;
    private bool _isAddingTask;
    private bool _isSavingTask;
    private bool _showTaskAddedFeedback;
    private bool _showCompleted;
    private bool _restoreFocusToTaskHeading;
    private bool _failNextSave;
    private bool _usesDiagnosticFixture;
    private string? _taskSaveError;
    [Parameter]
    [SupplyParameterFromQuery]
    public string? State { get; set; }

    private string DateLabel { get; set; } = string.Empty;

    private string DateSource { get; set; } = "generated";

    private static string RenderHost => OperatingSystem.IsBrowser() ? "browser" : "server";

    private int CompletedCount => _tasks.Count(static task => task.IsCompleted);

    private bool IsFirstRun { get; set; }

    private bool UsesPlanningLayout { get; set; }

    private bool ShowsFirstRunPrompt => IsFirstRun && _tasks.Count is 0;

    private string PlanningGridClass =>
        IsFirstRun
            ? "my-day-planning-grid is-first-run"
            : "my-day-planning-grid";

    private string PlanDescription =>
        _tasks.Count is 0
            ? "Nothing planned yet."
            : $"{_tasks.Count} task{(_tasks.Count is 1 ? string.Empty : "s")} planned";

    private List<TaskListItem> OpenTasks =>
        SortTasks(_tasks.Where(static task => !task.IsCompleted)).ToList();

    private List<TaskListItem> CompletedTasks =>
        _tasks.Where(static task => task.IsCompleted).ToList();

    private TaskListItem? SelectedTask =>
        _tasks.FirstOrDefault(task => task.Id == _selectedTaskId);

    private IReadOnlyList<string> AvailableListNames =>
        listCatalog.Lists.Select(static list => list.Name).ToArray();

    private string DefaultListName =>
        listCatalog.GetDefaultList()?.Name ?? "Tasks";

    private string OpenTasksEmptyText =>
        _tasks.Count is 0 ? "No tasks yet." : "All tasks complete.";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_restoreFocusToTaskHeading)
        {
            _restoreFocusToTaskHeading = false;
            if (ShowsFirstRunPrompt && _firstRunPrompt is not null)
            {
                await _firstRunPrompt.FocusAsync();
            }
            else
            {
                await _interop.FocusAfterRenderAsync(_taskHeadingElement);
            }
        }
    }

    protected override async Task OnInitializedAsync()
    {
        listCatalog.Changed += HandleListsChanged;

        if (!componentState.TryTakeFromJson<string>(
                DateLabelPersistenceKey,
                out var persistedDateLabel)
            || string.IsNullOrWhiteSpace(persistedDateLabel))
        {
            DateLabel = DateOnly.FromDateTime(DateTime.Today)
                .ToString("dddd, MMMM d", System.Globalization.CultureInfo.CurrentCulture);
        }
        else
        {
            DateLabel = persistedDateLabel;
            DateSource = "restored";
        }

        _persistingSubscription = componentState.RegisterOnPersisting(PersistDateLabelAsync);

        var scenario = State?.Trim().ToUpperInvariant();
        _usesDiagnosticFixture = !string.IsNullOrWhiteSpace(scenario);
        if (_usesDiagnosticFixture)
        {
            _failNextSave = string.Equals(
                scenario,
                "SAVE-ERROR",
                StringComparison.Ordinal);
            IsFirstRun = string.Equals(
                scenario,
                "EMPTY",
                StringComparison.Ordinal);
            UsesPlanningLayout = scenario is not "POPULATED";
            if (UsesPlanningLayout)
            {
                SeedSuggestions(
                    !string.Equals(
                        scenario,
                        "NO-SUGGESTIONS",
                        StringComparison.Ordinal)
                    && !IsFirstRun);
                if (string.Equals(
                    scenario,
                    "SUGGESTION-ADDED",
                    StringComparison.Ordinal))
                {
                    await AddSuggestionAtAsync(0);
                }
            }
            else
            {
                _tasks.AddRange(listCatalog.GetMyDayTasks());
            }
        }
        else
        {
            await listCatalog.InitializeAsync(
                workspaceDataService,
                CancellationToken.None);
            _tasks.AddRange(listCatalog.GetMyDayTasks());
            UsesPlanningLayout = listCatalog.IsWorkspaceBacked;
            IsFirstRun = UsesPlanningLayout && listCatalog.GetTasks().Count is 0;
            if (UsesPlanningLayout)
            {
                _suggestions.AddRange(listCatalog.GetMyDaySuggestions());
            }
        }
    }

    private IEnumerable<TaskListItem> SortTasks(IEnumerable<TaskListItem> tasks) =>
        _sortOrder switch
        {
            TaskSortOrder.Title => tasks.OrderBy(
                static task => task.Title,
                StringComparer.CurrentCulture),
            TaskSortOrder.Important => tasks.OrderByDescending(
                static task => task.IsImportant)
                .ThenBy(static task => task.Id),
            _ => tasks,
        };

    private void SeedSuggestions(bool includeSuggestions)
    {
        if (!includeSuggestions)
        {
            return;
        }

        _suggestions.AddRange(
        [
            CreateSuggestion("Review homepage concepts", "Work", "Overdue"),
            CreateSuggestion("Send revised scope", "Work", "Due today"),
            CreateSuggestion("Outline Friday's project update", "Tasks", "From yesterday"),
            CreateSuggestion(
                "Book annual checkup",
                "Personal",
                "Important",
                isImportant: true),
            CreateSuggestion("Buy lemons", "Shopping", "Due soon"),
        ]);
    }

    private async Task ToggleTaskCompletionAsync(int taskId)
    {
        var task = _tasks.FirstOrDefault(item => item.Id == taskId);
        if (task is not null)
        {
            var isCompleted = !task.IsCompleted;
            _taskUndoState.RecordCompletion(task, isCompleted);
            if (SelectedTask is null)
            {
                _restoreFocusToTaskHeading = true;
            }

            await listCatalog.UpdateTaskAsync(
                task with { IsCompleted = isCompleted },
                CancellationToken.None);
        }
    }

    private async Task ToggleTaskImportanceAsync(int taskId)
    {
        var task = _tasks.FirstOrDefault(item => item.Id == taskId);
        if (task is not null)
        {
            await listCatalog.UpdateTaskAsync(
                task with { IsImportant = !task.IsImportant },
                CancellationToken.None);
        }
    }

    private void OpenTask(int taskId)
    {
        _selectedTaskId = taskId;
    }

    private void CloseTask()
    {
        _selectedTaskId = null;
    }

    private async Task UpdateTaskAsync(TaskListItem updatedTask)
    {
        var currentTask = _tasks.FirstOrDefault(task => task.Id == updatedTask.Id);
        if (currentTask is not null
            && currentTask.IsCompleted != updatedTask.IsCompleted)
        {
            _taskUndoState.RecordCompletion(currentTask, updatedTask.IsCompleted);
        }

        await listCatalog.UpdateTaskAsync(updatedTask, CancellationToken.None);
    }

    private async Task DeleteTaskAsync(int taskId)
    {
        ClearSuggestionUndo(taskId);
        var position = _tasks.FindIndex(task => task.Id == taskId);
        if (position < 0)
        {
            return;
        }

        _taskUndoState.RecordDeletion(_tasks[position], position);
        _restoreFocusToTaskHeading = true;
        await listCatalog.DeleteTaskAsync(taskId, CancellationToken.None);
        _selectedTaskId = null;
    }

    private void ToggleSort()
    {
        _sortOrder = _sortOrder switch
        {
            TaskSortOrder.Default => TaskSortOrder.Important,
            TaskSortOrder.Important => TaskSortOrder.Title,
            _ => TaskSortOrder.Default,
        };
    }

    private void ToggleCompleted()
    {
        _showCompleted = !_showCompleted;
    }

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
        if (_isSavingTask)
        {
            return;
        }

        _isSavingTask = true;
        _taskSaveError = null;
        try
        {
            await Task.Delay(
                TimeSpan.FromMilliseconds(450),
                TimeProvider.System,
                CancellationToken.None);

            if (_failNextSave)
            {
                _failNextSave = false;
                _taskSaveError = "The task could not be saved.";
                return;
            }

            var defaultList = listCatalog.GetDefaultList();
            if (defaultList is null)
            {
                _taskSaveError = "No list is available for this task.";
                return;
            }

            var task = await listCatalog.CreateTaskAsync(
                defaultList.Id,
                title.Trim(),
                addToMyDay: true,
                CancellationToken.None);
            if (task is null)
            {
                _taskSaveError = "The task could not be added.";
                return;
            }

            _taskUndoState.Clear();
            _tasks.Add(task);
            _isAddingTask = false;
            _showTaskAddedFeedback = true;
            if (!_usesDiagnosticFixture)
            {
                IsFirstRun = false;
            }
        }
        catch (WorkspacePersistenceException)
        {
            _taskSaveError = "The task could not be added.";
        }
        finally
        {
            _isSavingTask = false;
        }
    }

    private async Task AddSuggestionAsync(int suggestionId)
    {
        var suggestionIndex = _suggestions.FindIndex(task => task.Id == suggestionId);
        if (suggestionIndex < 0)
        {
            return;
        }

        if (await AddSuggestionAtAsync(suggestionIndex))
        {
            _taskUndoState.Clear();
        }
    }

    private async Task UndoSuggestionAsync()
    {
        if (_lastAddedSuggestionId is int suggestionId)
        {
            var taskIndex = _tasks.FindIndex(task => task.Id == suggestionId);
            if (taskIndex < 0)
            {
                _lastAddedSuggestionId = null;
                await _taskHeadingElement.FocusAsync();
                return;
            }

            var task = _tasks[taskIndex];
            await listCatalog.RemoveMyDayTaskAsync(
                task.Id,
                CancellationToken.None);
            _tasks.RemoveAt(taskIndex);
            if (_selectedTaskId == task.Id)
            {
                _selectedTaskId = null;
            }

            _suggestions.Add(task);
            _suggestions.Sort(static (left, right) => left.Id.CompareTo(right.Id));
            _lastAddedSuggestionId = null;
            await _taskHeadingElement.FocusAsync();
        }
    }

    private async Task UndoTaskActionAsync()
    {
        var deletedTask = _taskUndoState.PendingDeletedTask;
        if (deletedTask is not null
            && !await listCatalog.RestoreTaskAsync(
                deletedTask,
                CancellationToken.None))
        {
            return;
        }

        var tasksBeforeUndo = _tasks.ToDictionary(static task => task.Id);
        if (_taskUndoState.Undo(_tasks))
        {
            var changedTasks = _tasks.Where(task =>
                !tasksBeforeUndo.TryGetValue(task.Id, out var previous)
                || previous != task).ToArray();
            foreach (var task in changedTasks)
            {
                if (deletedTask?.Id == task.Id)
                {
                    continue;
                }

                if (listCatalog.FindTask(task.Id) is not null)
                {
                    await listCatalog.UpdateTaskAsync(
                        task,
                        CancellationToken.None);
                }
            }

            if (SelectedTask is null)
            {
                _restoreFocusToTaskHeading = true;
            }
        }

    }

    private void ClearSuggestionUndo(int taskId)
    {
        if (_lastAddedSuggestionId == taskId)
        {
            _lastAddedSuggestionId = null;
        }
    }

    private Task PersistDateLabelAsync()
    {
        componentState.PersistAsJson(DateLabelPersistenceKey, DateLabel);
        return Task.CompletedTask;
    }

    private void HandleListsChanged(object? sender, EventArgs eventArgs)
    {
        for (var index = _tasks.Count - 1; index >= 0; index--)
        {
            var updatedTask = listCatalog.FindTask(_tasks[index].Id);
            if (updatedTask is null)
            {
                _tasks.RemoveAt(index);
            }
            else
            {
                _tasks[index] = updatedTask;
            }
        }

        StateHasChanged();
    }

    private TaskListItem CreateSuggestion(
        string title,
        string preferredListName,
        string dueLabel,
        bool isImportant = false) =>
        new(
            listCatalog.AllocateTaskId(),
            title,
            listCatalog.ResolveListName(preferredListName),
            dueLabel,
            IsImportant: isImportant);

    private async Task<bool> AddSuggestionAtAsync(int index)
    {
        if (index < 0 || index >= _suggestions.Count)
        {
            return false;
        }

        var suggestion = _suggestions[index] with
        {
            ListName = listCatalog.ResolveListName(_suggestions[index].ListName),
        };
        if (!await listCatalog.AddMyDayTaskAsync(
                suggestion,
                CancellationToken.None))
        {
            return false;
        }

        var suggestionPosition = _suggestions.FindIndex(
            task => task.Id == suggestion.Id);
        if (suggestionPosition >= 0)
        {
            _suggestions.RemoveAt(suggestionPosition);
        }

        if (_tasks.TrueForAll(task => task.Id != suggestion.Id))
        {
            _tasks.Add(suggestion);
        }

        _lastAddedSuggestionId = suggestion.Id;
        return true;
    }

    public ValueTask DisposeAsync()
    {
        listCatalog.Changed -= HandleListsChanged;
        _persistingSubscription?.Dispose();
        return _interop.DisposeAsync();
    }

    private enum TaskSortOrder
    {
        Default,
        Important,
        Title,
    }
}
