using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using Taduli.UI.Features.Tasks;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;

namespace Taduli.UI.Features.Home.Pages;

public sealed partial class Home
{
    private readonly List<TaskListItem> _tasks = [];
    private readonly List<TaskListItem> _suggestions = [];
    private NewTaskModel _newTask = new();
    private TaskListItem? _lastAddedSuggestion;
    private TaskSortOrder _sortOrder;
    private bool _isAddingTask;
    private bool _showCompleted;
    [Parameter]
    [SupplyParameterFromQuery]
    public string? State { get; set; }

    private static string DateLabel => DateOnly.FromDateTime(DateTime.Today)
        .ToString("dddd, MMMM d", System.Globalization.CultureInfo.CurrentCulture);

    private int CompletedCount => _tasks.Count(static task => task.IsCompleted);

    private bool UsesPlanningLayout { get; set; }

    private string PlanDescription =>
        OpenTasks.Count is 0
            ? "Nothing planned yet."
            : $"{OpenTasks.Count} task{(OpenTasks.Count is 1 ? string.Empty : "s")} planned";

    private List<TaskListItem> OpenTasks =>
        SortTasks(_tasks.Where(static task => !task.IsCompleted)).ToList();

    private List<TaskListItem> CompletedTasks =>
        _tasks.Where(static task => task.IsCompleted).ToList();

    private Icon CompletedDisclosureIcon =>
        _showCompleted
            ? new Icons.Regular.Size16.ChevronDown()
            : new Icons.Regular.Size16.ChevronRight();

    protected override void OnInitialized()
    {
        var scenario = State?.Trim().ToUpperInvariant();
        UsesPlanningLayout = scenario is not null and not "POPULATED";

        if (UsesPlanningLayout)
        {
            SeedSuggestions(
                !string.Equals(scenario, "NO-SUGGESTIONS", StringComparison.Ordinal)
                && !string.Equals(scenario, "EMPTY", StringComparison.Ordinal));
            if (string.Equals(scenario, "SUGGESTION-ADDED", StringComparison.Ordinal))
            {
                AddSuggestionFromSeed(0);
            }
        }
        else
        {
            _tasks.AddRange(
            [
                new TaskListItem(1, "Review homepage concepts", "Work", "10:30 AM", IsImportant: true),
                new TaskListItem(2, "Send notes to the team", "Work", "1:00 PM"),
                new TaskListItem(3, "Pick up groceries", "Personal", "Today"),
                new TaskListItem(4, "Read 15 pages", "Personal", "Today"),
                new TaskListItem(5, "Plan the week", "Tasks", "Today", IsCompleted: true),
                new TaskListItem(6, "Water the plants", "Personal", "Today", IsCompleted: true),
            ]);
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
            new TaskListItem(11, "Review homepage concepts", "Work", "Overdue"),
            new TaskListItem(12, "Send revised scope", "Work", "Due today"),
            new TaskListItem(13, "Outline Friday's project update", "Tasks", "From yesterday"),
            new TaskListItem(14, "Book annual checkup", "Personal", "Important"),
            new TaskListItem(15, "Buy lemons", "Shopping", "Due soon"),
        ]);
    }

    private void AddSuggestionFromSeed(int index)
    {
        if (_suggestions.Count <= index)
        {
            return;
        }

        var suggestion = _suggestions[index];
        _suggestions.RemoveAt(index);
        _tasks.Add(suggestion);
        _lastAddedSuggestion = suggestion;
    }

    private Task ToggleTaskCompletionAsync(int taskId)
    {
        ReplaceTask(
            taskId,
            static task => task with { IsCompleted = !task.IsCompleted });
        return Task.CompletedTask;
    }

    private Task ToggleTaskImportanceAsync(int taskId)
    {
        ReplaceTask(
            taskId,
            static task => task with { IsImportant = !task.IsImportant });
        return Task.CompletedTask;
    }

    private void ReplaceTask(int taskId, Func<TaskListItem, TaskListItem> replacement)
    {
        var index = _tasks.FindIndex(task => task.Id == taskId);
        if (index >= 0)
        {
            _tasks[index] = replacement(_tasks[index]);
        }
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
        _newTask = new NewTaskModel();
        _isAddingTask = true;
    }

    private void CancelAddTask()
    {
        _isAddingTask = false;
    }

    private Task AddTaskAsync()
    {
        var title = _newTask.Title.Trim();
        var nextId = _tasks.Select(static task => task.Id)
            .Concat(_suggestions.Select(static task => task.Id))
            .DefaultIfEmpty()
            .Max() + 1;
        _tasks.Add(new TaskListItem(nextId, title, "Tasks", "Today"));
        _isAddingTask = false;
        return Task.CompletedTask;
    }

    private Task AddSuggestionAsync(int suggestionId)
    {
        var suggestion = _suggestions.FirstOrDefault(task => task.Id == suggestionId);
        if (suggestion is null)
        {
            return Task.CompletedTask;
        }

        _suggestions.Remove(suggestion);
        _tasks.Add(suggestion);
        _lastAddedSuggestion = suggestion;
        return Task.CompletedTask;
    }

    private Task UndoSuggestionAsync()
    {
        if (_lastAddedSuggestion is not null)
        {
            _tasks.RemoveAll(task => task.Id == _lastAddedSuggestion.Id);
            _suggestions.Add(_lastAddedSuggestion);
            _suggestions.Sort(static (left, right) => left.Id.CompareTo(right.Id));
            _lastAddedSuggestion = null;
        }

        return Task.CompletedTask;
    }

    private sealed class NewTaskModel
    {
        [Required]
        public string Title { get; set; } = string.Empty;
    }

    private enum TaskSortOrder
    {
        Default,
        Important,
        Title,
    }
}
