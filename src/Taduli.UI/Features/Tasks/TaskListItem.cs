using System.Globalization;

namespace Taduli.UI.Features.Tasks;

public sealed record class TaskListItem(
    int Id,
    string Title,
    string ListName,
    string DueLabel,
    bool IsCompleted = false,
    bool IsImportant = false,
    IReadOnlyList<TaskStepItem>? Steps = null,
    string Notes = "",
    Guid? SourceId = null,
    DateOnly WorkspaceTodayOn = default,
    string WorkspaceTimeZoneId = "UTC",
    DateOnly? DueOn = null,
    TimeOnly? DueTime = null,
    string? DueTimeZoneId = null,
    int Revision = 0)
{
    public IReadOnlyList<TaskStepItem> TaskSteps => Steps ?? [];

    public int CompletedStepCount =>
        TaskSteps.Count(static step => step.IsCompleted);

    public TaskListItem UpdateStep(int stepId, Func<TaskStepItem, TaskStepItem> update)
    {
        var steps = TaskSteps.Select(
            step => step.Id == stepId ? update(step) : step).ToArray();
        return this with { Steps = steps };
    }

    public TaskListItem AddStep(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        var trimmedTitle = title.Trim();
        if (trimmedTitle.Length is 0)
        {
            return this;
        }

        var nextId = TaskSteps.Select(static step => step.Id)
            .DefaultIfEmpty()
            .Max() + 1;
        return this with
        {
            Steps = [.. TaskSteps, new TaskStepItem(nextId, trimmedTitle)],
        };
    }

    public TaskListItem WithDueLabel(string dueLabel)
    {
        ArgumentNullException.ThrowIfNull(dueLabel);
        var trimmedLabel = dueLabel.Trim();
        if (trimmedLabel.Length is 0)
        {
            return this with
            {
                DueLabel = string.Empty,
                DueOn = null,
                DueTime = null,
                DueTimeZoneId = null,
            };
        }

        var today = WorkspaceTodayOn == default
            ? DateOnly.FromDateTime(DateTime.Today)
            : WorkspaceTodayOn;
        var schedule = ParseSchedule(trimmedLabel, today);
        return this with
        {
            DueLabel = trimmedLabel,
            DueOn = schedule.DueOn ?? DueOn,
            DueTime = schedule.DueTime,
            DueTimeZoneId = schedule.DueOn is DateOnly
                ? WorkspaceTimeZoneId
                : DueTimeZoneId,
        };
    }

    private static (DateOnly? DueOn, TimeOnly? DueTime) ParseSchedule(
        string dueLabel,
        DateOnly today)
    {
        if (TryParseRelativeSchedule(
                dueLabel,
                "Today",
                today,
                out var todayTime))
        {
            return (today, todayTime);
        }

        if (TryParseRelativeSchedule(
                dueLabel,
                "Tomorrow",
                today.AddDays(1),
                out var tomorrowTime))
        {
            return (today.AddDays(1), tomorrowTime);
        }

        if (dueLabel.Equals("Due today", StringComparison.OrdinalIgnoreCase))
        {
            return (today, null);
        }

        if (dueLabel.Equals("Overdue", StringComparison.OrdinalIgnoreCase))
        {
            return (today.AddDays(-1), null);
        }

        if (dueLabel.Equals("Due soon", StringComparison.OrdinalIgnoreCase))
        {
            return (today.AddDays(7), null);
        }

        if (DateTime.TryParse(
                dueLabel,
                CultureInfo.CurrentCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out var parsedDate))
        {
            TimeOnly? parsedTime = parsedDate.TimeOfDay == TimeSpan.Zero
                ? default
                : TimeOnly.FromTimeSpan(parsedDate.TimeOfDay);
            return (DateOnly.FromDateTime(parsedDate), parsedTime);
        }

        return (null, null);
    }

    private static bool TryParseRelativeSchedule(
        string dueLabel,
        string relativeDay,
        DateOnly dueOn,
        out TimeOnly? dueTime)
    {
        dueTime = null;
        if (dueLabel.Equals(relativeDay, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        const string CommaSeparator = ", ";
        const string AtSeparator = " at ";
        var prefix = $"{relativeDay}{CommaSeparator}";
        if (!dueLabel.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            prefix = $"{relativeDay}{AtSeparator}";
            if (!dueLabel.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        var timeText = dueLabel[prefix.Length..];
        if (!TimeOnly.TryParse(
                timeText,
                CultureInfo.CurrentCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out var parsedTime))
        {
            return false;
        }

        dueTime = parsedTime;
        return dueOn != default;
    }
}
