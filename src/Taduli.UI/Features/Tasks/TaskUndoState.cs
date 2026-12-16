namespace Taduli.UI.Features.Tasks;

public sealed class TaskUndoState
{
    private UndoOperation? _pendingOperation;

    public bool CanUndo => _pendingOperation is not null;

    public TaskListItem? PendingDeletedTask =>
        _pendingOperation?.Kind is UndoOperationKind.Delete
            ? _pendingOperation.Task
            : null;

    public string FeedbackTitle =>
        _pendingOperation?.Kind switch
        {
            UndoOperationKind.Delete => "Task deleted",
            UndoOperationKind.Complete => "Task completed",
            UndoOperationKind.Reopen => "Task reopened",
            _ => string.Empty,
        };

    public string TaskTitle => _pendingOperation?.Task.Title ?? string.Empty;

    public void RecordCompletion(TaskListItem task, bool isCompleted)
    {
        ArgumentNullException.ThrowIfNull(task);

        if (task.IsCompleted == isCompleted)
        {
            return;
        }

        _pendingOperation = new UndoOperation(
            isCompleted
                ? UndoOperationKind.Complete
                : UndoOperationKind.Reopen,
            task,
            PreviousIsCompleted: task.IsCompleted);
    }

    public void RecordDeletion(TaskListItem task, int originalPosition)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentOutOfRangeException.ThrowIfNegative(originalPosition);

        _pendingOperation = new UndoOperation(
            UndoOperationKind.Delete,
            task,
            OriginalPosition: originalPosition);
    }

    public bool Undo(IList<TaskListItem> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);

        if (_pendingOperation is not { } operation)
        {
            return false;
        }

        _pendingOperation = null;

        if (operation.Kind is UndoOperationKind.Delete)
        {
            if (tasks.Any(task => task.Id == operation.Task.Id))
            {
                return false;
            }

            tasks.Insert(
                Math.Min(operation.OriginalPosition, tasks.Count),
                operation.Task);
            return true;
        }

        var index = -1;
        for (var currentIndex = 0; currentIndex < tasks.Count; currentIndex++)
        {
            if (tasks[currentIndex].Id == operation.Task.Id)
            {
                index = currentIndex;
                break;
            }
        }

        if (index < 0)
        {
            return false;
        }

        tasks[index] = tasks[index] with
        {
            IsCompleted = operation.PreviousIsCompleted,
        };
        return true;
    }

    public void Clear() => _pendingOperation = null;

    private sealed record class UndoOperation(
        UndoOperationKind Kind,
        TaskListItem Task,
        bool PreviousIsCompleted = false,
        int OriginalPosition = 0);

    private enum UndoOperationKind
    {
        Complete,
        Reopen,
        Delete,
    }
}
