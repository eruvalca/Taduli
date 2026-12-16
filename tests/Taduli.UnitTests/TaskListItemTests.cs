using Taduli.UI.Features.Tasks;

namespace Taduli.UnitTests;

public sealed class TaskListItemTests
{
    [Fact]
    public void WithDueLabelCreatesStructuredSchedule()
    {
        var task = new TaskListItem(
            1,
            "Review concepts",
            "Work",
            string.Empty,
            WorkspaceTodayOn: new DateOnly(2026, 12, 15),
            WorkspaceTimeZoneId: "UTC");

        var updatedTask = task.WithDueLabel("Tomorrow at 9:30 AM");

        updatedTask.DueLabel.ShouldBe("Tomorrow at 9:30 AM");
        updatedTask.DueOn.ShouldBe(new DateOnly(2026, 12, 16));
        updatedTask.DueTime.ShouldBe(new TimeOnly(9, 30));
        updatedTask.DueTimeZoneId.ShouldBe("UTC");
    }

    [Fact]
    public void AddStepAppendsTrimmedStepWithNextIdentifier()
    {
        var task = new TaskListItem(
            1,
            "Review concepts",
            "Work",
            "Today",
            Steps:
            [
                new TaskStepItem(2, "Gather drafts"),
                new TaskStepItem(5, "Share notes"),
            ]);

        var updatedTask = task.AddStep("  Leave feedback  ");

        task.TaskSteps.Count.ShouldBe(2);
        updatedTask.TaskSteps.Select(static step => step.Id)
            .ShouldBe([2, 5, 6]);
        updatedTask.TaskSteps[^1].Title.ShouldBe("Leave feedback");
        updatedTask.TaskSteps[^1].IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public void AddStepIgnoresEmptyTitle()
    {
        var task = new TaskListItem(1, "Review concepts", "Work", "Today");

        var updatedTask = task.AddStep("  ");

        updatedTask.ShouldBeSameAs(task);
    }

    [Fact]
    public void UpdateStepOnlyChangesRequestedStep()
    {
        var task = new TaskListItem(
            1,
            "Review concepts",
            "Work",
            "Today",
            Steps:
            [
                new TaskStepItem(1, "Gather drafts"),
                new TaskStepItem(2, "Leave feedback"),
            ]);

        var updatedTask = task.UpdateStep(
            2,
            static step => step with
            {
                Title = "Review feedback",
                IsCompleted = true,
            });

        updatedTask.TaskSteps[0].ShouldBe(task.TaskSteps[0]);
        updatedTask.TaskSteps[1].Title.ShouldBe("Review feedback");
        updatedTask.TaskSteps[1].IsCompleted.ShouldBeTrue();
        updatedTask.CompletedStepCount.ShouldBe(1);
    }
}
