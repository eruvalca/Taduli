using System.Globalization;
using System.Text;
using Taduli.SharedKernel.Workspaces;
using Taduli.UI.Features.Tasks;

namespace Taduli.UI.Features.Lists;

public sealed class ListCatalog
{
    private const int MaximumListNameLength = 80;

    private static readonly Guid _tasksListId =
        Guid.Parse("f5b823ce-7bb1-4f0d-b0ca-cf3bb39e5d01");

    private static readonly Guid _workListId =
        Guid.Parse("a6a06d78-2f5f-4f5c-b7dc-6a7b7f8c3e02");

    private static readonly Guid _personalListId =
        Guid.Parse("0d9f86a9-a1c7-4c50-8d7f-0f30edee0a03");

    private static readonly Guid _shoppingListId =
        Guid.Parse("aef3fbd1-9b49-4479-87b3-a6a14b8f4e04");

    private readonly List<ListSummary> _lists =
    [
        new(
            Id: _tasksListId,
            Name: "Tasks",
            RouteName: "tasks",
            IsDefault: true,
            TaskCount: 0,
            OpenTaskCount: 0),
        new(
            Id: _workListId,
            Name: "Work",
            RouteName: "work",
            IsDefault: false,
            TaskCount: 0,
            OpenTaskCount: 0),
        new(
            Id: _personalListId,
            Name: "Personal",
            RouteName: "personal",
            IsDefault: false,
            TaskCount: 0,
            OpenTaskCount: 0),
        new(
            Id: _shoppingListId,
            Name: "Shopping",
            RouteName: "shopping",
            IsDefault: false,
            TaskCount: 0,
            OpenTaskCount: 0),
    ];

    private readonly List<TaskListItem> _tasks =
    [
        new(
            1,
            "Review homepage concepts",
            "Work",
            "Today, 10:30 AM",
            IsImportant: true,
            Steps:
            [
                new TaskStepItem(1, "Gather homepage drafts", IsCompleted: true),
                new TaskStepItem(2, "Leave feedback on the shortlist"),
            ],
            Notes: "Focus on hierarchy and the first-run experience."),
        new(2, "Send notes to the team", "Work", "Today, 1:00 PM"),
        new(3, "Pick up groceries", "Personal", "Today"),
        new(4, "Read 15 pages", "Personal", "Today"),
        new(5, "Plan the week", "Tasks", "Today", IsCompleted: true),
        new(6, "Water the plants", "Personal", "Today", IsCompleted: true),
        new(7, "Oat milk", "Shopping", string.Empty),
        new(8, "Dish soap", "Shopping", string.Empty),
        new(9, "Coffee beans", "Shopping", string.Empty),
        new(10, "Send revised scope", "Work", "Tomorrow"),
    ];

    private readonly Dictionary<string, Guid> _listIdsByAlias = new(
        StringComparer.OrdinalIgnoreCase)
    {
        ["Tasks"] = _tasksListId,
        ["Work"] = _workListId,
        ["Personal"] = _personalListId,
        ["Shopping"] = _shoppingListId,
    };

    private readonly HashSet<int> _myDayTaskIds = [1, 2, 3, 4, 5, 6];
    private Task? _initializationTask;
    private IWorkspaceDataService? _workspaceDataService;
    private int _nextTaskId = 11;

    public event EventHandler? Changed;

    public IReadOnlyList<ListSummary> Lists =>
        _lists.Select(GetSummary).ToArray();

    public bool IsWorkspaceBacked { get; private set; }

    public Task InitializeAsync(
        IWorkspaceDataService workspaceDataService,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspaceDataService);
        _workspaceDataService = workspaceDataService;
        return _initializationTask ??=
            InitializeCoreAsync(cancellationToken);
    }

    public ListMutationResult Create(string? name)
    {
        var validationError = ValidateName(name, excludedListId: null, out var trimmedName);
        if (validationError is not null)
        {
            return ListMutationResult.Failure(validationError);
        }

        var list = new ListSummary(
            Id: Guid.NewGuid(),
            Name: trimmedName,
            RouteName: CreateUniqueRouteName(trimmedName, excludedListId: null),
            IsDefault: false,
            TaskCount: 0,
            OpenTaskCount: 0);

        _lists.Add(list);
        _listIdsByAlias[trimmedName] = list.Id;
        NotifyChanged();
        return ListMutationResult.Success(GetSummary(list));
    }

    public ListMutationResult Rename(Guid listId, string? name)
    {
        var index = _lists.FindIndex(list => list.Id == listId);
        if (index < 0)
        {
            return ListMutationResult.Failure("This list no longer exists.");
        }

        var validationError = ValidateName(name, listId, out var trimmedName);
        if (validationError is not null)
        {
            return ListMutationResult.Failure(validationError);
        }

        var current = _lists[index];
        var renamed = current with
        {
            Name = trimmedName,
            RouteName = CreateUniqueRouteName(trimmedName, listId),
        };

        _lists[index] = renamed;
        _listIdsByAlias[trimmedName] = listId;
        for (var taskIndex = 0; taskIndex < _tasks.Count; taskIndex++)
        {
            if (_tasks[taskIndex].ListName.Equals(current.Name, StringComparison.OrdinalIgnoreCase))
            {
                _tasks[taskIndex] = _tasks[taskIndex] with { ListName = renamed.Name };
            }
        }

        NotifyChanged();
        return ListMutationResult.Success(GetSummary(renamed));
    }

    public bool Delete(Guid listId)
    {
        var list = _lists.SingleOrDefault(candidate => candidate.Id == listId);
        if (list is null || _lists.Count is 1)
        {
            return false;
        }

        var destination = _lists.First(candidate => candidate.Id != listId);
        if (list.IsDefault)
        {
            var destinationIndex = _lists.IndexOf(destination);
            destination = destination with { IsDefault = true };
            _lists[destinationIndex] = destination;
        }

        for (var taskIndex = 0; taskIndex < _tasks.Count; taskIndex++)
        {
            if (_tasks[taskIndex].ListName.Equals(list.Name, StringComparison.OrdinalIgnoreCase))
            {
                _tasks[taskIndex] = _tasks[taskIndex] with { ListName = destination.Name };
            }
        }

        _lists.Remove(list);
        NotifyChanged();
        return true;
    }

    public ListSummary? FindById(Guid listId)
    {
        var list = _lists.SingleOrDefault(candidate => candidate.Id == listId);
        return list is null ? null : GetSummary(list);
    }

    public ListSummary? FindByRouteName(string? routeName)
    {
        if (string.IsNullOrWhiteSpace(routeName))
        {
            return null;
        }

        var list = _lists.SingleOrDefault(
            candidate => candidate.RouteName.Equals(routeName, StringComparison.OrdinalIgnoreCase));
        return list is null ? null : GetSummary(list);
    }

    public ListSummary? GetDeletionDestination(Guid listId)
    {
        var list = _lists.FirstOrDefault(candidate => candidate.Id != listId);
        return list is null ? null : GetSummary(list);
    }

    public IReadOnlyList<TaskListItem> GetTasks(Guid listId)
    {
        var list = _lists.SingleOrDefault(candidate => candidate.Id == listId);
        return list is null
            ? []
            : _tasks
                .Where(task => task.ListName.Equals(list.Name, StringComparison.OrdinalIgnoreCase))
                .ToArray();
    }

    public IReadOnlyList<TaskListItem> GetTasks() => _tasks.ToArray();

    public IReadOnlyList<TaskListItem> GetMyDayTasks() =>
        _tasks.Where(task => _myDayTaskIds.Contains(task.Id)).ToArray();

    public IReadOnlyList<TaskListItem> GetMyDaySuggestions() =>
        _tasks
            .Where(task =>
                !task.IsCompleted
                && !_myDayTaskIds.Contains(task.Id))
            .ToArray();

    public bool IsInMyDay(int taskId) => _myDayTaskIds.Contains(taskId);

    public IReadOnlyList<TaskListItem> GetImportantTasks() =>
        _tasks
            .Where(static task => task.IsImportant && !task.IsCompleted)
            .ToArray();

    public IReadOnlyList<TaskListGroup> GetPlannedTaskGroups() =>
        _tasks
            .Where(static task =>
                !task.IsCompleted
                && GetPlannedGroupTitle(task.DueLabel) is not null)
            .GroupBy(
                static task => GetPlannedGroupTitle(task.DueLabel)!,
                StringComparer.Ordinal)
            .OrderBy(static group => GetPlannedGroupOrder(group.Key))
            .Select(static group => new TaskListGroup(
                group.Key,
                group.ToArray()))
            .ToArray();

    public IReadOnlyList<TaskListItem> SearchTasks(string? query)
    {
        var searchTerm = query?.Trim() ?? string.Empty;
        return searchTerm.Length is 0
            ? []
            : _tasks
                .Where(task => task.Title.Contains(
                    searchTerm,
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();
    }

    public TaskListItem? FindTask(int taskId) =>
        _tasks.SingleOrDefault(task => task.Id == taskId);

    public ListSummary? GetDefaultList()
    {
        var list = _lists.FirstOrDefault(static candidate => candidate.IsDefault)
                   ?? _lists.FirstOrDefault();
        return list is null ? null : GetSummary(list);
    }

    public string ResolveListName(string? preferredName)
    {
        if (!string.IsNullOrWhiteSpace(preferredName))
        {
            var directMatch = _lists.FirstOrDefault(
                list => list.Name.Equals(preferredName, StringComparison.OrdinalIgnoreCase));
            if (directMatch is not null)
            {
                return directMatch.Name;
            }

            if (_listIdsByAlias.TryGetValue(preferredName, out var listId))
            {
                var aliasedList = _lists.FirstOrDefault(list => list.Id == listId);
                if (aliasedList is not null)
                {
                    return aliasedList.Name;
                }
            }
        }

        return GetDefaultList()?.Name ?? string.Empty;
    }

    public int AllocateTaskId() => _nextTaskId++;

    public TaskListItem? AddTask(Guid listId, string? title)
    {
        var list = _lists.SingleOrDefault(candidate => candidate.Id == listId);
        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (list is null || trimmedTitle.Length is 0)
        {
            return null;
        }

        var task = new TaskListItem(
            AllocateTaskId(),
            trimmedTitle,
            list.Name,
            string.Empty);
        return AddTask(task) ? task : null;
    }

    public async Task<TaskListItem?> CreateTaskAsync(
        Guid listId,
        string? title,
        bool addToMyDay,
        CancellationToken cancellationToken = default)
    {
        var trimmedTitle = title?.Trim() ?? string.Empty;
        var list = _lists.SingleOrDefault(candidate => candidate.Id == listId);
        if (list is null || trimmedTitle.Length is 0)
        {
            return null;
        }

        if (!IsWorkspaceBacked || _workspaceDataService is null)
        {
            var localTask = new TaskListItem(
                AllocateTaskId(),
                trimmedTitle,
                list.Name,
                string.Empty);
            return AddTask(localTask, addToMyDay) ? localTask : null;
        }

        var persistedTask = await _workspaceDataService.CreateTaskAsync(
            new CreateWorkspaceTaskRequest(
                listId,
                trimmedTitle,
                addToMyDay),
            cancellationToken);
        var task = ToTaskListItem(persistedTask, AllocateTaskId());
        return AddTask(task, addToMyDay) ? task : null;
    }

    public bool ToggleTaskCompletion(int taskId)
    {
        return ReplaceTask(
            taskId,
            static task => task with { IsCompleted = !task.IsCompleted });
    }

    public bool ToggleTaskImportance(int taskId)
    {
        return ReplaceTask(
            taskId,
            static task => task with { IsImportant = !task.IsImportant });
    }

    public bool AddTask(TaskListItem task)
    {
        return AddTask(task, addToMyDay: false);
    }

    public bool AddMyDayTask(TaskListItem task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return AddMyDayTaskLocal(task);
    }

    private bool AddMyDayTaskLocal(TaskListItem task)
    {
        if (_tasks.Exists(existing => existing.Id == task.Id))
        {
            var added = _myDayTaskIds.Add(task.Id);
            if (added)
            {
                NotifyChanged();
            }

            return true;
        }

        return AddTask(task, addToMyDay: true);
    }

    private bool AddTask(TaskListItem task, bool addToMyDay)
    {
        ArgumentNullException.ThrowIfNull(task);

        if (!IsExistingListName(task.ListName)
            || _tasks.Exists(existing => existing.Id == task.Id))
        {
            return false;
        }

        _tasks.Add(task);
        if (addToMyDay)
        {
            _myDayTaskIds.Add(task.Id);
        }

        _nextTaskId = Math.Max(_nextTaskId, task.Id + 1);
        NotifyChanged();
        return true;
    }

    public bool UpdateTask(TaskListItem updatedTask)
        => UpdateTaskLocal(updatedTask);

    private bool UpdateTaskLocal(TaskListItem updatedTask)
    {
        ArgumentNullException.ThrowIfNull(updatedTask);

        return IsExistingListName(updatedTask.ListName)
               && ReplaceTask(updatedTask.Id, _ => updatedTask);
    }

    public async Task<bool> UpdateTaskAsync(
        TaskListItem updatedTask,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(updatedTask);

        var currentTask = _tasks.SingleOrDefault(task => task.Id == updatedTask.Id);
        var destinationList = _lists.SingleOrDefault(
            list => list.Name.Equals(
                updatedTask.ListName,
                StringComparison.OrdinalIgnoreCase));
        if (currentTask is null || destinationList is null)
        {
            return false;
        }

        if (!IsWorkspaceBacked
            || _workspaceDataService is null
            || updatedTask.SourceId is not Guid sourceId)
        {
            return UpdateTaskLocal(updatedTask);
        }

        var persistedTask = await _workspaceDataService.UpdateTaskAsync(
            sourceId,
            new UpdateWorkspaceTaskRequest(
                destinationList.Id,
                updatedTask.Title,
                updatedTask.Notes,
                updatedTask.IsCompleted,
                updatedTask.IsImportant,
                updatedTask.TaskSteps
                    .Select(static step => new UpdateWorkspaceTaskStep(
                        step.SourceId,
                        step.Title,
                        step.IsCompleted))
                    .ToArray()),
            cancellationToken);
        ReplaceTask(
            updatedTask.Id,
            _ => ToTaskListItem(persistedTask, updatedTask.Id));
        return true;
    }

    public bool DeleteTask(int taskId)
        => DeleteTaskLocal(taskId);

    private bool DeleteTaskLocal(int taskId)
    {
        var index = _tasks.FindIndex(task => task.Id == taskId);
        if (index < 0)
        {
            return false;
        }

        _tasks.RemoveAt(index);
        _myDayTaskIds.Remove(taskId);
        NotifyChanged();
        return true;
    }

    public async Task<bool> DeleteTaskAsync(
        int taskId,
        CancellationToken cancellationToken = default)
    {
        var task = _tasks.SingleOrDefault(candidate => candidate.Id == taskId);
        if (task is null)
        {
            return false;
        }

        if (IsWorkspaceBacked
            && _workspaceDataService is not null
            && task.SourceId is Guid sourceId)
        {
            await _workspaceDataService.DeleteTaskAsync(
                sourceId,
                cancellationToken);
        }

        return DeleteTaskLocal(taskId);
    }

    public async Task<bool> AddMyDayTaskAsync(
        TaskListItem task,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(task);

        if (!IsWorkspaceBacked
            || _workspaceDataService is null
            || task.SourceId is not Guid sourceId)
        {
            return AddMyDayTaskLocal(task);
        }

        await _workspaceDataService.SetTaskInMyDayAsync(
            sourceId,
            isInMyDay: true,
            cancellationToken);
        var added = _myDayTaskIds.Add(task.Id);
        if (added)
        {
            NotifyChanged();
        }

        return true;
    }

    public async Task<bool> RemoveMyDayTaskAsync(
        int taskId,
        CancellationToken cancellationToken = default)
    {
        var task = _tasks.SingleOrDefault(candidate => candidate.Id == taskId);
        if (task is null)
        {
            return false;
        }

        if (IsWorkspaceBacked
            && _workspaceDataService is not null
            && task.SourceId is Guid sourceId)
        {
            await _workspaceDataService.SetTaskInMyDayAsync(
                sourceId,
                isInMyDay: false,
                cancellationToken);
        }

        var removed = _myDayTaskIds.Remove(taskId);
        if (removed)
        {
            NotifyChanged();
        }

        return removed;
    }

    private async Task InitializeCoreAsync(CancellationToken cancellationToken)
    {
        if (_workspaceDataService is null)
        {
            return;
        }

        var snapshot = await _workspaceDataService.GetWorkspaceAsync(
            cancellationToken);
        if (snapshot is null)
        {
            return;
        }

        LoadWorkspace(snapshot);
    }

    private void LoadWorkspace(WorkspaceSnapshot snapshot)
    {
        _lists.Clear();
        _tasks.Clear();
        _myDayTaskIds.Clear();
        _listIdsByAlias.Clear();

        foreach (var sourceList in snapshot.Lists)
        {
            var list = new ListSummary(
                sourceList.Id,
                sourceList.Name,
                CreateUniqueRouteName(sourceList.Name, excludedListId: null),
                sourceList.IsDefault,
                TaskCount: 0,
                OpenTaskCount: 0);
            _lists.Add(list);
            _listIdsByAlias[sourceList.Name] = sourceList.Id;
        }

        foreach (var sourceTask in snapshot.Tasks)
        {
            var task = ToTaskListItem(sourceTask, AllocateTaskId());
            _tasks.Add(task);
            if (sourceTask.IsInMyDay)
            {
                _myDayTaskIds.Add(task.Id);
            }
        }

        IsWorkspaceBacked = true;
        NotifyChanged();
    }

    private TaskListItem ToTaskListItem(WorkspaceTask sourceTask, int taskId)
    {
        var listName = _lists
            .Single(list => list.Id == sourceTask.ListId)
            .Name;
        return new TaskListItem(
            taskId,
            sourceTask.Title,
            listName,
            sourceTask.DueLabel,
            sourceTask.IsCompleted,
            sourceTask.IsImportant,
            sourceTask.Steps
                .Select(static (step, index) => new TaskStepItem(
                    index + 1,
                    step.Title,
                    step.IsCompleted,
                    step.Id))
                .ToArray(),
            sourceTask.Notes,
            sourceTask.Id);
    }

    private ListSummary GetSummary(ListSummary list)
    {
        var tasks = _tasks
            .Where(task => task.ListName.Equals(list.Name, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return list with
        {
            TaskCount = tasks.Length,
            OpenTaskCount = tasks.Count(static task => !task.IsCompleted),
        };
    }

    private string? ValidateName(
        string? name,
        Guid? excludedListId,
        out string trimmedName)
    {
        trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length is 0)
        {
            return "List name is required.";
        }

        if (trimmedName.Length > MaximumListNameLength)
        {
            return $"List names must be {MaximumListNameLength} characters or fewer.";
        }

        var requestedName = trimmedName;
        var duplicate = _lists.Exists(list =>
            list.Id != excludedListId &&
            list.Name.Equals(requestedName, StringComparison.OrdinalIgnoreCase));
        return duplicate
            ? $"A list named \"{trimmedName}\" already exists."
            : null;
    }

    private string CreateUniqueRouteName(string name, Guid? excludedListId)
    {
        var baseRouteName = CreateRouteName(name);
        var routeName = baseRouteName;
        var suffix = 2;
        while (routeName.Equals("new", StringComparison.OrdinalIgnoreCase)
               || _lists.Exists(list =>
                   list.Id != excludedListId
                   && list.RouteName.Equals(
                       routeName,
                       StringComparison.OrdinalIgnoreCase)))
        {
            routeName = $"{baseRouteName}-{suffix.ToString(CultureInfo.InvariantCulture)}";
            suffix++;
        }

        return routeName;
    }

    private static string CreateRouteName(string name)
    {
        var routeName = new StringBuilder(name.Length);
        var needsSeparator = false;
        foreach (var originalCharacter in name.Trim())
        {
            var character = char.ToLowerInvariant(originalCharacter);
            if (char.IsLetterOrDigit(character))
            {
                if (needsSeparator && routeName.Length > 0)
                {
                    routeName.Append('-');
                }

                routeName.Append(character);
                needsSeparator = false;
            }
            else
            {
                needsSeparator = true;
            }
        }

        return routeName.Length is 0 ? "list" : routeName.ToString();
    }

    private bool ReplaceTask(int taskId, Func<TaskListItem, TaskListItem> replacement)
    {
        var index = _tasks.FindIndex(task => task.Id == taskId);
        if (index < 0)
        {
            return false;
        }

        _tasks[index] = replacement(_tasks[index]);
        NotifyChanged();
        return true;
    }

    private void NotifyChanged() => Changed?.Invoke(this, EventArgs.Empty);

    private bool IsExistingListName(string listName) =>
        _lists.Exists(
            list => list.Name.Equals(listName, StringComparison.OrdinalIgnoreCase));

    private static string? GetPlannedGroupTitle(string dueLabel)
    {
        var trimmedLabel = dueLabel.Trim();
        if (trimmedLabel.Length is 0
            || trimmedLabel.Equals("Important", StringComparison.OrdinalIgnoreCase)
            || trimmedLabel.Equals(
                "From yesterday",
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (trimmedLabel.Equals("Overdue", StringComparison.OrdinalIgnoreCase))
        {
            return "Overdue";
        }

        if (trimmedLabel.Equals(
                "Due today",
                StringComparison.OrdinalIgnoreCase)
            || trimmedLabel.StartsWith(
                "Today",
                StringComparison.OrdinalIgnoreCase))
        {
            return "Today";
        }

        if (trimmedLabel.StartsWith("Tomorrow", StringComparison.OrdinalIgnoreCase))
        {
            return "Tomorrow";
        }

        return "Later";
    }

    private static int GetPlannedGroupOrder(string groupTitle) =>
        groupTitle switch
        {
            "Overdue" => 0,
            "Today" => 1,
            "Tomorrow" => 2,
            _ => 3,
        };
}
