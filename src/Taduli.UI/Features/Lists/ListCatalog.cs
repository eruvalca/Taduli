using System.Globalization;
using System.Text;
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
        new(2, "Send notes to the team", "Work", "1:00 PM"),
        new(3, "Pick up groceries", "Personal", "Today"),
        new(4, "Read 15 pages", "Personal", "Today"),
        new(5, "Plan the week", "Tasks", "Today", IsCompleted: true),
        new(6, "Water the plants", "Personal", "Today", IsCompleted: true),
        new(7, "Oat milk", "Shopping", "Today"),
        new(8, "Dish soap", "Shopping", "Today"),
        new(9, "Coffee beans", "Shopping", "Today"),
    ];

    public event EventHandler? Changed;

    public IReadOnlyList<ListSummary> Lists =>
        _lists.Select(GetSummary).ToArray();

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

    public TaskListItem? FindTask(int taskId) =>
        _tasks.SingleOrDefault(task => task.Id == taskId);

    public TaskListItem? AddTask(Guid listId, string? title)
    {
        var list = _lists.SingleOrDefault(candidate => candidate.Id == listId);
        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (list is null || trimmedTitle.Length is 0)
        {
            return null;
        }

        var nextId = _tasks.Select(static task => task.Id).DefaultIfEmpty().Max() + 1;
        var task = new TaskListItem(nextId, trimmedTitle, list.Name, "Today");
        _tasks.Add(task);
        NotifyChanged();
        return task;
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

    public bool UpdateTask(TaskListItem updatedTask)
    {
        return UpsertTask(updatedTask, requireExisting: true);
    }

    public bool UpsertTask(TaskListItem task)
    {
        return UpsertTask(task, requireExisting: false);
    }

    private bool UpsertTask(TaskListItem task, bool requireExisting)
    {
        ArgumentNullException.ThrowIfNull(task);

        if (!_lists.Exists(
                list => list.Name.Equals(task.ListName, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        var index = _tasks.FindIndex(candidate => candidate.Id == task.Id);
        if (index < 0)
        {
            if (requireExisting)
            {
                return false;
            }

            _tasks.Add(task);
            NotifyChanged();
            return true;
        }

        _tasks[index] = task;
        NotifyChanged();
        return true;
    }

    public bool DeleteTask(int taskId)
    {
        var index = _tasks.FindIndex(task => task.Id == taskId);
        if (index < 0)
        {
            return false;
        }

        _tasks.RemoveAt(index);
        NotifyChanged();
        return true;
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
}
