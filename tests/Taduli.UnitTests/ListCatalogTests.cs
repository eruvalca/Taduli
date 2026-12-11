using Taduli.UI.Features.Lists;

namespace Taduli.UnitTests;

public sealed class ListCatalogTests
{
    [Fact]
    public void CreateAddsTrimmedListWithUniqueRouteAndNotifiesSubscribers()
    {
        var catalog = new ListCatalog();
        var changeCount = 0;
        catalog.Changed += (_, _) => changeCount++;

        var first = catalog.Create("  Reading  ");
        var second = catalog.Create("Reading list");

        first.Succeeded.ShouldBeTrue();
        first.List.ShouldNotBeNull();
        first.List.Name.ShouldBe("Reading");
        first.List.RouteName.ShouldBe("reading");
        first.List.Href.ShouldBe("/lists/reading");
        first.List.TaskCount.ShouldBe(0);

        second.Succeeded.ShouldBeTrue();
        second.List.ShouldNotBeNull();
        second.List.RouteName.ShouldBe("reading-list");
        catalog.Lists.Count.ShouldBe(6);
        changeCount.ShouldBe(2);
    }

    [Fact]
    public void CreateRejectsEmptyDuplicateAndOverlongNamesWithoutChangingCatalog()
    {
        var catalog = new ListCatalog();
        var initialCount = catalog.Lists.Count;
        var changeCount = 0;
        catalog.Changed += (_, _) => changeCount++;

        catalog.Create(string.Empty).Succeeded.ShouldBeFalse();
        catalog.Create(" shopping ").Succeeded.ShouldBeFalse();
        catalog.Create(new string('a', 81)).Succeeded.ShouldBeFalse();

        catalog.Lists.Count.ShouldBe(initialCount);
        changeCount.ShouldBe(0);
    }

    [Fact]
    public void CreateReservesTheCreateDialogRoute()
    {
        var catalog = new ListCatalog();

        var result = catalog.Create("New");

        result.Succeeded.ShouldBeTrue();
        result.List.ShouldNotBeNull();
        result.List.RouteName.ShouldBe("new-2");
        catalog.FindByRouteName("new-2")?.Id.ShouldBe(result.List.Id);
    }

    [Fact]
    public void RenameUpdatesRouteAndExistingTaskListName()
    {
        var catalog = new ListCatalog();
        var shopping = catalog.FindByRouteName("shopping").ShouldNotBeNull();

        var result = catalog.Rename(shopping.Id, "Weekend Shopping");

        result.Succeeded.ShouldBeTrue();
        result.List.ShouldNotBeNull();
        result.List.Name.ShouldBe("Weekend Shopping");
        result.List.RouteName.ShouldBe("weekend-shopping");
        catalog.FindByRouteName("shopping").ShouldBeNull();
        catalog.GetTasks(shopping.Id)
            .ShouldAllBe(static task => task.ListName == "Weekend Shopping");
    }

    [Fact]
    public void UpdateTaskSharesMovedTaskWithListQueries()
    {
        var catalog = new ListCatalog();
        var reading = catalog.Create("Reading").List.ShouldNotBeNull();
        var task = catalog.FindTask(1).ShouldNotBeNull();

        catalog.UpdateTask(task with { ListName = reading.Name }).ShouldBeTrue();

        catalog.GetTasks(reading.Id).ShouldContain(
            movedTask => movedTask.Id == task.Id
                         && movedTask.ListName == "Reading");
        catalog.FindTask(task.Id)?.ListName.ShouldBe("Reading");
    }

    [Fact]
    public void DeleteMovesTasksToRemainingList()
    {
        var catalog = new ListCatalog();
        var shopping = catalog.FindByRouteName("shopping").ShouldNotBeNull();
        var tasks = catalog.FindByRouteName("tasks").ShouldNotBeNull();
        var initialTaskCount = tasks.TaskCount;

        catalog.Delete(shopping.Id).ShouldBeTrue();

        catalog.FindById(shopping.Id).ShouldBeNull();
        var updatedTasks = catalog.FindById(tasks.Id).ShouldNotBeNull();
        updatedTasks.TaskCount.ShouldBe(initialTaskCount + 3);
        catalog.GetTasks(tasks.Id)
            .Where(static task => task.Id is 7 or 8 or 9)
            .ShouldAllBe(static task => task.ListName == "Tasks");
    }
}
