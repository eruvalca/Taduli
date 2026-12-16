using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;
using Taduli.SharedKernel.Workspaces;
using Taduli.UI.Features.Lists;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;

namespace Taduli.UI.Features.Tasks.Components;

public sealed partial class TaskWorkspaceView(
    ListCatalog listCatalog,
    NavigationManager navigationManager,
    IJSRuntime jsRuntime,
    IWorkspaceDataService workspaceDataService) : IAsyncDisposable
{
    private const string TitleId = "workspace-view-title";

    private readonly TaskWorkspaceViewInterop _interop = new(jsRuntime);
    private TaskDetailsDrawer? _taskDetailsDrawer;
    private ElementReference _taskHeadingElement;
    private bool _restoreTaskDetailsFocus;
    private bool _restoreSearchFocus;
    private bool _restoreTaskHeadingFocus;
    private int? _selectedTaskId;
    private string SearchText { get; set; } = string.Empty;

    [Parameter]
    [EditorRequired]
    public TaskViewKind ViewKind { get; set; }

    [Parameter]
    public string? SearchQuery { get; set; }

    private bool IsSearch => ViewKind is TaskViewKind.Search;

    private bool HasSearchQuery => !string.IsNullOrWhiteSpace(SearchQuery);

    private string SearchQueryText => SearchQuery?.Trim() ?? string.Empty;

    private string Eyebrow =>
        IsSearch ? "Workspace" : "Smart list";

    private string Title =>
        ViewKind switch
        {
            TaskViewKind.Important => "Important",
            TaskViewKind.Planned => "Planned",
            _ => "Search",
        };

    private string Description =>
        ViewKind switch
        {
            TaskViewKind.Important => "Tasks you’ve starred across all lists.",
            TaskViewKind.Planned => "Tasks with due dates, grouped by day.",
            TaskViewKind.Search when !HasSearchQuery || SearchResultCount is 0 =>
                "Find tasks by title.",
            TaskViewKind.Search => SearchResultCount is 1
                ? "1 result across all lists."
                : string.Concat(
                    SearchResultCount.ToString(CultureInfo.CurrentCulture),
                    " results across all lists."),
            _ => string.Empty,
        };

    private Icon? HeaderIcon =>
        ViewKind switch
        {
            TaskViewKind.Important => new Icons.Regular.Size20.Star(),
            TaskViewKind.Planned => new Icons.Regular.Size20.Calendar(),
            _ => null,
        };

    private IReadOnlyList<TaskListItem> SearchResults =>
        listCatalog.SearchTasks(SearchQuery);

    private int SearchResultCount => SearchResults.Count;

    private IReadOnlyList<TaskListGroup> TaskGroups =>
        ViewKind switch
        {
            TaskViewKind.Important => GetImportantGroups(),
            TaskViewKind.Planned => listCatalog.GetPlannedTaskGroups(),
            _ => GetSearchGroups(),
        };

    private static IReadOnlyList<TaskListItem> EmptyTasks { get; } = [];

    private TaskListItem? SelectedTask =>
        listCatalog.FindTask(_selectedTaskId ?? -1);

    private IReadOnlyList<string> AvailableListNames =>
        listCatalog.Lists.Select(static list => list.Name).ToArray();

    private string EmptyText =>
        ViewKind switch
        {
            TaskViewKind.Important => "No important tasks yet.",
            TaskViewKind.Planned => "No tasks with due dates yet.",
            _ => string.Empty,
        };

    private string TaskSectionLabel =>
        IsSearch ? "Search results" : $"{Title} tasks";

    protected override async Task OnInitializedAsync()
    {
        listCatalog.Changed += HandleListsChanged;
        await listCatalog.InitializeAsync(
            workspaceDataService,
            CancellationToken.None);
    }

    protected override void OnParametersSet()
    {
        SearchText = SearchQueryText;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_restoreTaskHeadingFocus)
        {
            _restoreTaskHeadingFocus = false;
            await _taskHeadingElement.FocusAsync();
        }
        else if (_restoreTaskDetailsFocus
                 && _taskDetailsDrawer is not null
                 && SelectedTask is not null)
        {
            _restoreTaskDetailsFocus = false;
            await _taskDetailsDrawer.FocusCompletionAsync();
        }

        if (_restoreSearchFocus)
        {
            _restoreSearchFocus = false;
            await _interop.FocusSearchAsync();
        }
    }

    private IReadOnlyList<TaskListGroup> GetImportantGroups()
    {
        var tasks = listCatalog.GetImportantTasks();
        return tasks.Count is 0
            ? []
            : [new TaskListGroup(string.Empty, tasks)];
    }

    private IReadOnlyList<TaskListGroup> GetSearchGroups()
    {
        var tasks = SearchResults;
        return tasks.Count is 0
            ? []
            : [new TaskListGroup(string.Empty, tasks)];
    }

    private async Task ToggleTaskCompletionAsync(int taskId)
    {
        RestoreFocusAfterTaskAction(ViewKind is not TaskViewKind.Search);

        var task = listCatalog.FindTask(taskId);
        if (task is not null)
        {
            await listCatalog.UpdateTaskAsync(
                task with { IsCompleted = !task.IsCompleted },
                CancellationToken.None);
        }
    }

    private async Task ReopenTaskAsync(int taskId)
    {
        RestoreFocusAfterTaskAction(removesFocusedControl: true);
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
        RestoreFocusAfterTaskAction(
            ViewKind is TaskViewKind.Important);

        var task = listCatalog.FindTask(taskId);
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

    private Task<bool> UpdateTaskAsync(TaskListItem task) =>
        listCatalog.UpdateTaskAsync(task, CancellationToken.None);

    private async Task DeleteTaskAsync(int taskId)
    {
        if (await listCatalog.DeleteTaskAsync(
                taskId,
                CancellationToken.None))
        {
            _selectedTaskId = null;
        }
    }

    private async Task SubmitSearchAsync()
    {
        SearchText = await _interop.GetSearchQueryAsync();
        var query = SearchText.Trim();
        navigationManager.NavigateTo(
            query.Length is 0
                ? "/search"
                : $"/search?q={Uri.EscapeDataString(query)}",
            new NavigationOptions { ReplaceHistoryEntry = true });
    }

    private void ClearSearch()
    {
        _restoreSearchFocus = true;
        SearchText = string.Empty;
        navigationManager.NavigateTo(
            "/search",
            new NavigationOptions { ReplaceHistoryEntry = true });
    }

    private static string GetGroupHeadingId(TaskListGroup group) =>
        string.IsNullOrWhiteSpace(group.Title)
            ? $"{TitleId}-tasks"
            : $"{TitleId}-{group.Title.ToUpperInvariant()}";

    private string GetDisplayDueLabel(TaskListItem task)
    {
        if (ViewKind is TaskViewKind.Planned)
        {
            const string TodayPrefix = "Today, ";
            return task.DueLabel.StartsWith(
                    TodayPrefix,
                    StringComparison.OrdinalIgnoreCase)
                ? task.DueLabel[TodayPrefix.Length..]
                : task.DueLabel;
        }

        const string SearchableTodayPrefix = "Today, ";
        return task.DueLabel.Replace(
            SearchableTodayPrefix,
            "Today at ",
            StringComparison.OrdinalIgnoreCase);
    }

    private void HandleListsChanged(object? sender, EventArgs eventArgs) =>
        StateHasChanged();

    private void RestoreFocusAfterTaskAction(bool removesFocusedControl)
    {
        if (!removesFocusedControl)
        {
            return;
        }

        if (SelectedTask is null)
        {
            _restoreTaskHeadingFocus = true;
        }
        else
        {
            _restoreTaskDetailsFocus = true;
        }
    }

    public async ValueTask DisposeAsync()
    {
        listCatalog.Changed -= HandleListsChanged;
        await _interop.DisposeAsync();
    }
}
