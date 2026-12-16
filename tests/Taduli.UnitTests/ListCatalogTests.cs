using System.Globalization;
using Taduli.SharedKernel.Workspaces;
using Taduli.UI.Features.Lists;
using Taduli.UI.Features.Tasks;

namespace Taduli.UnitTests;

public sealed class ListCatalogTests
{
    [Fact]
    public async Task ConcurrentTaskUpdatesMergeStaleSnapshotsInOrder()
    {
        var listId = Guid.NewGuid();
        var sourceTaskId = Guid.NewGuid();
        var snapshot = CreateSnapshot(
            listId,
            sourceTaskId,
            isInMyDay: true);
        var firstSaveStarted =
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirstSave =
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = new List<UpdateWorkspaceTaskRequest>();
        var dataService = new WorkspaceDataServiceStub(snapshot)
        {
            UpdateTaskHandler = async (_, request, cancellationToken) =>
            {
                requests.Add(request);
                if (requests.Count is 1)
                {
                    firstSaveStarted.SetResult();
                    await releaseFirstSave.Task.WaitAsync(cancellationToken);
                }

                return CreateWorkspaceTask(
                    sourceTaskId,
                    listId,
                    request,
                    isInMyDay: true);
            },
        };
        var catalog = new ListCatalog();
        await catalog.InitializeAsync(
            dataService,
            TestContext.Current.CancellationToken);
        var originalTask = catalog.GetMyDayTasks().Single();

        var starSave = catalog.UpdateTaskAsync(
            originalTask with { IsImportant = true },
            TestContext.Current.CancellationToken);
        await firstSaveStarted.Task.WaitAsync(
            TestContext.Current.CancellationToken);
        var completionSave = catalog.UpdateTaskAsync(
            originalTask with { IsCompleted = true },
            TestContext.Current.CancellationToken);
        releaseFirstSave.SetResult();

        await Task.WhenAll(starSave, completionSave);

        requests.Count.ShouldBe(2);
        requests[0].IsImportant.ShouldBeTrue();
        requests[0].IsCompleted.ShouldBeFalse();
        requests[1].IsImportant.ShouldBeTrue();
        requests[1].IsCompleted.ShouldBeTrue();
        var finalTask = catalog.GetMyDayTasks().Single();
        finalTask.IsImportant.ShouldBeTrue();
        finalTask.IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public async Task FailedTaskUpdateRollsBackOptimisticState()
    {
        var listId = Guid.NewGuid();
        var sourceTaskId = Guid.NewGuid();
        var dataService = new WorkspaceDataServiceStub(
            CreateSnapshot(listId, sourceTaskId, isInMyDay: true))
        {
            UpdateTaskHandler = static (_, _, _) =>
                Task.FromException<WorkspaceTask>(
                    new WorkspacePersistenceException("Save failed.")),
        };
        var catalog = new ListCatalog();
        await catalog.InitializeAsync(
            dataService,
            TestContext.Current.CancellationToken);
        var originalTask = catalog.GetMyDayTasks().Single();

        var saved = await catalog.UpdateTaskAsync(
            originalTask with { IsImportant = true },
            TestContext.Current.CancellationToken);

        saved.ShouldBeFalse();
        catalog.GetMyDayTasks().Single().IsImportant.ShouldBeFalse();
    }

    [Fact]
    public async Task ConsecutiveFailedTaskUpdatesRollBackToPersistedState()
    {
        var listId = Guid.NewGuid();
        var sourceTaskId = Guid.NewGuid();
        var firstSaveStarted =
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirstSave =
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var saveCount = 0;
        var dataService = new WorkspaceDataServiceStub(
            CreateSnapshot(listId, sourceTaskId, isInMyDay: true))
        {
            UpdateTaskHandler = async (_, _, cancellationToken) =>
            {
                saveCount++;
                if (saveCount is 1)
                {
                    firstSaveStarted.SetResult();
                    await releaseFirstSave.Task.WaitAsync(cancellationToken);
                }

                throw new WorkspacePersistenceException("Save failed.");
            },
        };
        var catalog = new ListCatalog();
        await catalog.InitializeAsync(
            dataService,
            TestContext.Current.CancellationToken);
        var originalTask = catalog.GetMyDayTasks().Single();

        var starSave = catalog.UpdateTaskAsync(
            originalTask with { IsImportant = true },
            TestContext.Current.CancellationToken);
        await firstSaveStarted.Task.WaitAsync(
            TestContext.Current.CancellationToken);
        var completionSave = catalog.UpdateTaskAsync(
            originalTask with { IsCompleted = true },
            TestContext.Current.CancellationToken);
        releaseFirstSave.SetResult();

        var results = await Task.WhenAll(starSave, completionSave);

        results.ShouldAllBe(static result => !result);
        var finalTask = catalog.GetMyDayTasks().Single();
        finalTask.IsImportant.ShouldBeFalse();
        finalTask.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task WorkspaceListCreatesWithPersistentIdentifier()
    {
        var listId = Guid.NewGuid();
        var persistedListId = Guid.NewGuid();
        var sourceTaskId = Guid.NewGuid();
        CreateWorkspaceTaskRequest? createdTaskRequest = null;
        var dataService = new WorkspaceDataServiceStub(
            CreateSnapshot(listId, sourceTaskId, isInMyDay: true))
        {
            CreateListHandler = (_, _) => Task.FromResult(
                new WorkspaceList(
                    persistedListId,
                    "Reading",
                    IsDefault: false)),
            CreateTaskHandler = (request, _) =>
            {
                createdTaskRequest = request;
                return Task.FromResult(
                    new WorkspaceTask(
                        Guid.NewGuid(),
                        request.ListId,
                        request.Title,
                        string.Empty,
                        new DateOnly(2026, 12, 15),
                        "UTC",
                        DueOn: null,
                        DueTime: null,
                        DueTimeZoneId: null,
                        IsCompleted: false,
                        IsImportant: false,
                        IsInMyDay: request.AddToMyDay,
                        Steps: [],
                        Notes: string.Empty));
            },
        };
        var catalog = new ListCatalog();
        await catalog.InitializeAsync(
            dataService,
            TestContext.Current.CancellationToken);

        var result = await catalog.CreateAsync(
            "Reading",
            TestContext.Current.CancellationToken);
        var task = await catalog.CreateTaskAsync(
            result.List.ShouldNotBeNull().Id,
            "Read a chapter",
            addToMyDay: false,
            TestContext.Current.CancellationToken);

        result.List.Id.ShouldBe(persistedListId);
        task.ShouldNotBeNull();
        createdTaskRequest.ShouldNotBeNull();
        createdTaskRequest.ListId.ShouldBe(persistedListId);
    }

    [Fact]
    public async Task DeletionUndoRestoresWorkspaceTask()
    {
        var listId = Guid.NewGuid();
        var sourceTaskId = Guid.NewGuid();
        var restored = false;
        var dataService = new WorkspaceDataServiceStub(
            CreateSnapshot(listId, sourceTaskId, isInMyDay: true))
        {
            DeleteTaskHandler = static (_, _) => Task.CompletedTask,
            RestoreTaskHandler = (_, _) =>
            {
                restored = true;
                return Task.FromResult(
                    CreateSnapshot(
                            listId,
                            sourceTaskId,
                            isInMyDay: true)
                        .Tasks.Single());
            },
        };
        var catalog = new ListCatalog();
        await catalog.InitializeAsync(
            dataService,
            TestContext.Current.CancellationToken);
        var task = catalog.GetMyDayTasks().Single();

        (await catalog.DeleteTaskAsync(
            task.Id,
            TestContext.Current.CancellationToken)).ShouldBeTrue();
        (await catalog.RestoreTaskAsync(
            task,
            TestContext.Current.CancellationToken)).ShouldBeTrue();

        restored.ShouldBeTrue();
        catalog.GetMyDayTasks()
            .Single()
            .SourceId.ShouldBe(sourceTaskId);
    }

    [Fact]
    public async Task InitializeReplacesDemoStateWithAuthenticatedWorkspace()
    {
        var listId = Guid.NewGuid();
        var myDayTaskId = Guid.NewGuid();
        var suggestionTaskId = Guid.NewGuid();
        var dataService = new WorkspaceDataServiceStub(
            new WorkspaceSnapshot(
                [new WorkspaceList(listId, "Tasks", IsDefault: true)],
                [
                    new WorkspaceTask(
                        myDayTaskId,
                        listId,
                        "Planned task",
                        "Today",
                        WorkspaceTodayOn: new DateOnly(2026, 12, 15),
                        WorkspaceTimeZoneId: "UTC",
                        DueOn: new DateOnly(2026, 12, 15),
                        DueTime: null,
                        DueTimeZoneId: null,
                        IsCompleted: false,
                        IsImportant: false,
                        IsInMyDay: true,
                        Steps: [],
                        Notes: string.Empty),
                    new WorkspaceTask(
                        suggestionTaskId,
                        listId,
                        "Available task",
                        string.Empty,
                        WorkspaceTodayOn: new DateOnly(2026, 12, 15),
                        WorkspaceTimeZoneId: "UTC",
                        DueOn: null,
                        DueTime: null,
                        DueTimeZoneId: null,
                        IsCompleted: false,
                        IsImportant: true,
                        IsInMyDay: false,
                        Steps: [],
                        Notes: string.Empty),
                ]));
        var catalog = new ListCatalog();

        await catalog.InitializeAsync(
            dataService,
            TestContext.Current.CancellationToken);

        catalog.IsWorkspaceBacked.ShouldBeTrue();
        catalog.Lists.Select(static list => list.Name).ShouldBe(["Tasks"]);
        catalog.GetMyDayTasks()
            .Select(static task => task.Title)
            .ShouldBe(["Planned task"]);
        catalog.GetMyDaySuggestions()
            .Select(static task => task.Title)
            .ShouldBe(["Available task"]);
        catalog.GetTasks()
            .ShouldAllBe(static task => task.SourceId.HasValue);
    }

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
    public void AllocatedTaskIdsStayDistinctFromInsertedTasks()
    {
        var catalog = new ListCatalog();
        var list = catalog.GetDefaultList().ShouldNotBeNull();
        var insertedIds = Enumerable.Range(0, 5)
            .Select(_ => catalog.AllocateTaskId())
            .ToArray();

        foreach (var taskId in insertedIds)
        {
            catalog.AddTask(new TaskListItem(
                taskId,
                $"Suggestion {taskId.ToString(CultureInfo.InvariantCulture)}",
                list.Name,
                "Today")).ShouldBeTrue();
        }

        var next = catalog.AddTask(list.Id, "New task").ShouldNotBeNull();

        next.Id.ShouldBeGreaterThan(insertedIds.Max());
        catalog.GetTasks().Select(static task => task.Id).Distinct().Count()
            .ShouldBe(catalog.GetTasks().Count);
    }

    [Fact]
    public void AddTaskRejectsDuplicateIdWithoutOverwritingExistingTask()
    {
        var catalog = new ListCatalog();
        var original = catalog.FindTask(1).ShouldNotBeNull();

        catalog.AddTask(original with { Title = "Replacement" }).ShouldBeFalse();

        catalog.FindTask(1)?.Title.ShouldBe(original.Title);
    }

    [Fact]
    public void MyDayTasksRetainMembershipAcrossListNavigation()
    {
        var catalog = new ListCatalog();
        var tasks = catalog.FindByRouteName("tasks").ShouldNotBeNull();
        var taskId = catalog.AllocateTaskId();
        var task = new TaskListItem(taskId, "Persisted task", tasks.Name, "Today");

        catalog.AddMyDayTask(task).ShouldBeTrue();

        catalog.GetMyDayTasks().ShouldContain(task);
        catalog.GetTasks(tasks.Id).ShouldContain(task);
        catalog.IsInMyDay(taskId).ShouldBeTrue();

        catalog.DeleteTask(taskId).ShouldBeTrue();
        catalog.GetMyDayTasks().ShouldNotContain(
            candidate => candidate.Id == taskId);
        catalog.IsInMyDay(taskId).ShouldBeFalse();
    }

    [Fact]
    public void SmartViewsProjectCurrentOpenTaskState()
    {
        var catalog = new ListCatalog();

        catalog.GetImportantTasks().Select(static task => task.Id)
            .ShouldBe([1]);

        catalog.GetPlannedTaskGroups()
            .Select(static group => group.Title)
            .ShouldBe(["Today", "Tomorrow"]);
        catalog.GetPlannedTaskGroups()[0].Items
            .Select(static task => task.Id)
            .ShouldBe([1, 2, 3, 4]);
        catalog.GetPlannedTaskGroups()[1].Items
            .Select(static task => task.Id)
            .ShouldBe([10]);

        catalog.ToggleTaskCompletion(1).ShouldBeTrue();
        catalog.ToggleTaskImportance(2).ShouldBeTrue();

        catalog.GetImportantTasks().Select(static task => task.Id)
            .ShouldBe([2]);
        catalog.GetPlannedTaskGroups()
            .ShouldAllBe(
                static group => group.Items.All(static task => !task.IsCompleted));
    }

    [Fact]
    public void PlannedViewNormalizesSchedulingLabelsAndIgnoresStatusLabels()
    {
        var catalog = new ListCatalog();
        var list = catalog.GetDefaultList().ShouldNotBeNull();

        var overdue = catalog.AllocateTaskId();
        var dueToday = catalog.AllocateTaskId();
        var dueSoon = catalog.AllocateTaskId();
        var importantStatus = catalog.AllocateTaskId();
        var carriedForwardStatus = catalog.AllocateTaskId();
        catalog.AddTask(new TaskListItem(
            overdue,
            "Overdue task",
            list.Name,
            "Overdue")).ShouldBeTrue();
        catalog.AddTask(new TaskListItem(
            dueToday,
            "Due today task",
            list.Name,
            "Due today")).ShouldBeTrue();
        catalog.AddTask(new TaskListItem(
            dueSoon,
            "Due soon task",
            list.Name,
            "Due soon")).ShouldBeTrue();
        catalog.AddTask(new TaskListItem(
            importantStatus,
            "Important status task",
            list.Name,
            "Important")).ShouldBeTrue();
        catalog.AddTask(new TaskListItem(
            carriedForwardStatus,
            "Carried forward task",
            list.Name,
            "From yesterday")).ShouldBeTrue();

        var groups = catalog.GetPlannedTaskGroups();

        groups.Select(static group => group.Title)
            .ShouldBe(["Overdue", "Today", "Tomorrow", "Later"]);
        groups.Single(static group => string.Equals(
                group.Title,
                "Overdue",
                StringComparison.Ordinal))
            .Items.ShouldContain(task => task.Id == overdue);
        groups.Single(static group => string.Equals(
                group.Title,
                "Today",
                StringComparison.Ordinal))
            .Items.ShouldContain(task => task.Id == dueToday);
        groups.Single(static group => string.Equals(
                group.Title,
                "Later",
                StringComparison.Ordinal))
            .Items.ShouldContain(task => task.Id == dueSoon);
        groups.SelectMany(static group => group.Items)
            .ShouldNotContain(
                task => task.Id == importantStatus
                        || task.Id == carriedForwardStatus);
    }

    [Fact]
    public void SearchMatchesTaskTitlesAcrossAllLists()
    {
        var catalog = new ListCatalog();

        catalog.SearchTasks("HOMEpage").Select(static task => task.Id)
            .ShouldBe([1]);
        catalog.SearchTasks("soap").Select(static task => task.Id)
            .ShouldBe([8]);
        catalog.SearchTasks("   ").ShouldBeEmpty();
        catalog.SearchTasks("passport").ShouldBeEmpty();
    }

    [Fact]
    public void ResolveListNameTracksRenamesAndDeletedDefaultList()
    {
        var catalog = new ListCatalog();
        var tasks = catalog.FindByRouteName("tasks").ShouldNotBeNull();

        catalog.Rename(tasks.Id, "Inbox").Succeeded.ShouldBeTrue();

        catalog.ResolveListName("Tasks").ShouldBe("Inbox");
        catalog.GetDefaultList()?.Name.ShouldBe("Inbox");

        catalog.Delete(tasks.Id).ShouldBeTrue();

        catalog.ResolveListName("Tasks").ShouldBe("Work");
        catalog.GetDefaultList()?.Name.ShouldBe("Work");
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

    private sealed class WorkspaceDataServiceStub(WorkspaceSnapshot snapshot)
        : IWorkspaceDataService
    {
        public Func<
            CreateWorkspaceListRequest,
            CancellationToken,
            Task<WorkspaceList>>? CreateListHandler
        { get; init; }

        public Func<
            CreateWorkspaceTaskRequest,
            CancellationToken,
            Task<WorkspaceTask>>? CreateTaskHandler
        { get; init; }

        public Func<
            Guid,
            CancellationToken,
            Task>? DeleteTaskHandler
        { get; init; }

        public Func<
            Guid,
            CancellationToken,
            Task<WorkspaceTask>>? RestoreTaskHandler
        { get; init; }

        public Func<
            Guid,
            UpdateWorkspaceTaskRequest,
            CancellationToken,
            Task<WorkspaceTask>>? UpdateTaskHandler
        { get; init; }

        public Task<WorkspaceSnapshot?> GetWorkspaceAsync(
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<WorkspaceSnapshot?>(snapshot);
        }

        public Task<WorkspaceList> CreateListAsync(
            CreateWorkspaceListRequest request,
            CancellationToken cancellationToken = default) =>
            CreateListHandler?.Invoke(request, cancellationToken)
            ?? throw new NotSupportedException();

        public Task<WorkspaceList> UpdateListAsync(
            Guid listId,
            UpdateWorkspaceListRequest request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DeleteListAsync(
            Guid listId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<WorkspaceTask> CreateTaskAsync(
            CreateWorkspaceTaskRequest request,
            CancellationToken cancellationToken = default) =>
            CreateTaskHandler?.Invoke(request, cancellationToken)
            ?? throw new NotSupportedException();

        public Task<WorkspaceTask> UpdateTaskAsync(
            Guid taskId,
            UpdateWorkspaceTaskRequest request,
            CancellationToken cancellationToken = default) =>
            UpdateTaskHandler?.Invoke(
                taskId,
                request,
                cancellationToken)
            ?? throw new NotSupportedException();

        public Task DeleteTaskAsync(
            Guid taskId,
            CancellationToken cancellationToken = default) =>
            DeleteTaskHandler?.Invoke(taskId, cancellationToken)
            ?? throw new NotSupportedException();

        public Task<WorkspaceTask> RestoreTaskAsync(
            Guid taskId,
            CancellationToken cancellationToken = default) =>
            RestoreTaskHandler?.Invoke(taskId, cancellationToken)
            ?? throw new NotSupportedException();

        public Task SetTaskInMyDayAsync(
            Guid taskId,
            bool isInMyDay,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private static WorkspaceSnapshot CreateSnapshot(
        Guid listId,
        Guid taskId,
        bool isInMyDay) =>
        new(
            [new WorkspaceList(listId, "Tasks", IsDefault: true)],
            [
                new WorkspaceTask(
                    taskId,
                    listId,
                    "Persisted task",
                    "Today",
                    new DateOnly(2026, 12, 15),
                    "UTC",
                    new DateOnly(2026, 12, 15),
                    DueTime: null,
                    DueTimeZoneId: null,
                    IsCompleted: false,
                    IsImportant: false,
                    IsInMyDay: isInMyDay,
                    Steps: [],
                    Notes: string.Empty),
            ]);

    private static WorkspaceTask CreateWorkspaceTask(
        Guid taskId,
        Guid listId,
        UpdateWorkspaceTaskRequest request,
        bool isInMyDay) =>
        new(
            taskId,
            listId,
            request.Title,
            request.DueOn == new DateOnly(2026, 12, 15)
                ? "Today"
                : string.Empty,
            new DateOnly(2026, 12, 15),
            "UTC",
            request.DueOn,
            request.DueTime,
            request.DueTimeZoneId,
            request.IsCompleted,
            request.IsImportant,
            isInMyDay,
            request.Steps
                .Select(static (step, index) => new WorkspaceTaskStep(
                    step.Id ?? Guid.NewGuid(),
                    step.Title,
                    step.IsCompleted))
                .ToArray(),
            request.Notes);
}
