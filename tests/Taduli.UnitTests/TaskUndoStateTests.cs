using Taduli.UI.Features.Tasks;

namespace Taduli.UnitTests;

public sealed class TaskUndoStateTests
{
    [Fact]
    public void UndoCompletionRestoresOnlyPreviousCompletionState()
    {
        var originalTask = new TaskListItem(
            1,
            "Review concepts",
            "Work",
            "Today");
        var tasks = new List<TaskListItem>
        {
            originalTask with
            {
                Title = "Review final concepts",
                IsCompleted = true,
            },
        };
        var undoState = new TaskUndoState();
        undoState.RecordCompletion(originalTask, isCompleted: true);

        undoState.Undo(tasks).ShouldBeTrue();

        undoState.CanUndo.ShouldBeFalse();
        tasks[0].IsCompleted.ShouldBeFalse();
        tasks[0].Title.ShouldBe("Review final concepts");
    }

    [Fact]
    public void UndoDeletionRestoresTaskAtOriginalPositionWithPriorState()
    {
        var firstTask = new TaskListItem(1, "First", "Tasks", "Today");
        var deletedTask = new TaskListItem(
            2,
            "Deleted",
            "Personal",
            "Tomorrow",
            IsCompleted: true,
            IsImportant: true,
            Steps: [new TaskStepItem(1, "Done", IsCompleted: true)],
            Notes: "Keep these details.");
        var lastTask = new TaskListItem(3, "Last", "Work", "Today");
        var tasks = new List<TaskListItem> { firstTask, lastTask };
        var undoState = new TaskUndoState();
        undoState.RecordDeletion(deletedTask, originalPosition: 1);

        undoState.Undo(tasks).ShouldBeTrue();

        tasks.ShouldBe([firstTask, deletedTask, lastTask]);
        undoState.FeedbackTitle.ShouldBeEmpty();
    }

    [Fact]
    public void RecordReopenUsesReopenFeedback()
    {
        var task = new TaskListItem(
            1,
            "Completed task",
            "Tasks",
            "Today",
            IsCompleted: true);
        var undoState = new TaskUndoState();

        undoState.RecordCompletion(task, isCompleted: false);

        undoState.CanUndo.ShouldBeTrue();
        undoState.FeedbackTitle.ShouldBe("Task reopened");
        undoState.TaskTitle.ShouldBe("Completed task");
    }
}
