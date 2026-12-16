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
    Guid? SourceId = null)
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
}
