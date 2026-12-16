using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Taduli.Data;
using Taduli.Data.Entities;
using Taduli.SharedKernel.Workspaces;

namespace Taduli.Features.Workspaces;

internal sealed class WorkspaceRepository(
    IDbContextFactory<ApplicationDbContext> dbContextFactory,
    TimeProvider timeProvider)
{
    public async Task<WorkspaceSnapshot?> GetWorkspaceAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory
            .CreateDbContextAsync(cancellationToken);
        var workspace = await GetWorkspaceAsync(
            dbContext,
            userId,
            cancellationToken);
        var today = GetLocalDate(workspace.TimeZoneId);
        var lists = await dbContext.TaskLists
            .AsNoTracking()
            .Where(list => list.WorkspaceId == workspace.Id)
            .OrderByDescending(static list => list.IsDefault)
            .ThenBy(static list => list.Name)
            .Select(static list => new WorkspaceList(
                list.Id,
                list.Name,
                list.IsDefault))
            .ToListAsync(cancellationToken);
        var listIds = lists.Select(static list => list.Id).ToArray();
        var tasks = await dbContext.TaskItems
            .AsNoTracking()
            .Where(task => listIds.Contains(task.TaskListId))
            .OrderBy(static task => task.TaskListId)
            .ThenBy(static task => task.Position)
            .Include(static task => task.TaskList)
                .ThenInclude(static list => list.Workspace)
            .Include(static task => task.Steps)
            .Include(task => task.UserStates.Where(state => state.UserId == userId))
            .Include(task => task.MyDayEntries.Where(entry =>
                entry.UserId == userId && entry.LocalDate == today))
            .ToListAsync(cancellationToken);

        return new WorkspaceSnapshot(
            lists,
            tasks.Select(task => ToWorkspaceTask(task, today, userId)).ToArray());
    }

    public async Task<WorkspaceList> CreateListAsync(
        string userId,
        CreateWorkspaceListRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var name = ValidateListName(request.Name);

        await using var dbContext = await dbContextFactory
            .CreateDbContextAsync(cancellationToken);
        var workspace = await GetTrackedWorkspaceAsync(
            dbContext,
            userId,
            cancellationToken);
        if (await dbContext.TaskLists.AnyAsync(
                list => list.WorkspaceId == workspace.Id && list.Name == name,
                cancellationToken))
        {
            throw new InvalidOperationException(
                $"A list named \"{name}\" already exists.");
        }

        var now = timeProvider.GetUtcNow();
        var list = new TaskList
        {
            Name = name,
            IsDefault = false,
            CreatedByUserId = userId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Workspace = workspace,
        };
        list.Members.Add(new TaskListMember
        {
            UserId = userId,
            Role = TaskListRole.Owner,
            Position = await GetNextListPositionAsync(
                dbContext,
                userId,
                cancellationToken),
            AddedAtUtc = now,
            TaskList = list,
        });
        dbContext.TaskLists.Add(list);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new WorkspaceList(list.Id, list.Name, list.IsDefault);
    }

    public async Task<WorkspaceList> UpdateListAsync(
        string userId,
        Guid listId,
        UpdateWorkspaceListRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var name = ValidateListName(request.Name);

        await using var dbContext = await dbContextFactory
            .CreateDbContextAsync(cancellationToken);
        var list = await GetListAsync(
            dbContext,
            userId,
            listId,
            cancellationToken);
        if (await dbContext.TaskLists.AnyAsync(
                candidate =>
                    candidate.WorkspaceId == list.WorkspaceId
                    && candidate.Id != listId
                    && candidate.Name == name,
                cancellationToken))
        {
            throw new InvalidOperationException(
                $"A list named \"{name}\" already exists.");
        }

        list.Name = name;
        list.UpdatedAtUtc = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return new WorkspaceList(list.Id, list.Name, list.IsDefault);
    }

    public async Task DeleteListAsync(
        string userId,
        Guid listId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory
            .CreateDbContextAsync(cancellationToken);
        var lists = await dbContext.TaskLists
            .Include(static list => list.Workspace)
            .Where(list => list.Workspace.OwnerUserId == userId)
            .OrderByDescending(static list => list.IsDefault)
            .ThenBy(static list => list.Name)
            .ToListAsync(cancellationToken);
        var list = lists.SingleOrDefault(
            candidate => candidate.Id == listId)
            ?? throw new InvalidOperationException(
                "This list no longer exists.");

        if (lists.Count is 1)
        {
            throw new InvalidOperationException(
                "The final workspace list cannot be deleted.");
        }

        var destination = lists.First(candidate => candidate.Id != listId);
        if (list.IsDefault)
        {
            destination.IsDefault = true;
            destination.UpdatedAtUtc = timeProvider.GetUtcNow();
        }

        var tasks = await dbContext.TaskItems
            .Where(task => task.TaskListId == listId)
            .OrderBy(static task => task.Position)
            .ToListAsync(cancellationToken);
        var nextPosition = await GetNextTaskPositionAsync(
            dbContext,
            destination.Id,
            cancellationToken);
        foreach (var task in tasks)
        {
            task.TaskListId = destination.Id;
            task.TaskList = destination;
            task.Position = nextPosition++;
            task.UpdatedAtUtc = timeProvider.GetUtcNow();
        }

        dbContext.TaskLists.Remove(list);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<WorkspaceTask> CreateTaskAsync(
        string userId,
        CreateWorkspaceTaskRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ArgumentException(
                "A task title is required.",
                nameof(request));
        }

        var title = request.Title.Trim();

        await using var dbContext = await dbContextFactory
            .CreateDbContextAsync(cancellationToken);
        var list = await GetListAsync(
            dbContext,
            userId,
            request.ListId,
            cancellationToken);
        var now = timeProvider.GetUtcNow();
        var position = await GetNextTaskPositionAsync(
            dbContext,
            list.Id,
            cancellationToken);
        var task = new TaskItem
        {
            TaskListId = list.Id,
            ClientOperationId = Guid.NewGuid(),
            Title = title,
            Position = position,
            CreatedByUserId = userId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            TaskList = list,
        };
        dbContext.TaskItems.Add(task);

        var today = GetLocalDate(list.Workspace.TimeZoneId);
        if (request.AddToMyDay)
        {
            await AddToMyDayAsync(
                dbContext,
                task,
                userId,
                today,
                now,
                cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToWorkspaceTask(task, today, userId);
    }

    public async Task<WorkspaceTask> UpdateTaskAsync(
        string userId,
        Guid taskId,
        UpdateWorkspaceTaskRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ArgumentException(
                "A task title is required.",
                nameof(request));
        }

        var title = request.Title.Trim();

        await using var dbContext = await dbContextFactory
            .CreateDbContextAsync(cancellationToken);
        var task = await GetTaskAsync(
            dbContext,
            userId,
            taskId,
            cancellationToken);
        var destinationList = task.TaskListId == request.ListId
            ? task.TaskList
            : await GetListAsync(
                dbContext,
                userId,
                request.ListId,
                cancellationToken);
        var now = timeProvider.GetUtcNow();
        if (task.TaskListId != destinationList.Id)
        {
            task.Position = await GetNextTaskPositionAsync(
                dbContext,
                destinationList.Id,
                cancellationToken);
            task.TaskListId = destinationList.Id;
            task.TaskList = destinationList;
        }

        task.Title = title;
        task.Notes = request.Notes;
        task.DueOn = request.DueOn;
        task.DueTime = request.DueTime;
        task.DueTimeZoneId = request.DueTime is null
            ? request.DueTimeZoneId
            : request.DueTimeZoneId
              ?? destinationList.Workspace.TimeZoneId;
        task.CompletedAtUtc = request.IsCompleted ? task.CompletedAtUtc ?? now : null;
        task.UpdatedAtUtc = now;

        var userState = task.UserStates
            .SingleOrDefault(state =>
                string.Equals(state.UserId, userId, StringComparison.Ordinal));
        if (userState is null)
        {
            if (request.IsImportant)
            {
                task.UserStates.Add(new TaskUserState
                {
                    UserId = userId,
                    IsImportant = true,
                    TaskItem = task,
                });
            }
        }
        else if (!request.IsImportant)
        {
            dbContext.TaskUserStates.Remove(userState);
        }
        else
        {
            userState.IsImportant = true;
        }

        UpdateSteps(
            dbContext,
            task,
            request.Steps,
            now,
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToWorkspaceTask(
            task,
            GetLocalDate(destinationList.Workspace.TimeZoneId),
            userId);
    }

    public async Task DeleteTaskAsync(
        string userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory
            .CreateDbContextAsync(cancellationToken);
        var task = await GetTaskAsync(
            dbContext,
            userId,
            taskId,
            cancellationToken);
        task.DeletedAtUtc = timeProvider.GetUtcNow();
        task.UpdatedAtUtc = task.DeletedAtUtc.Value;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SetTaskInMyDayAsync(
        string userId,
        Guid taskId,
        bool isInMyDay,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory
            .CreateDbContextAsync(cancellationToken);
        var task = await GetTaskAsync(
            dbContext,
            userId,
            taskId,
            cancellationToken);
        var today = GetLocalDate(task.TaskList.Workspace.TimeZoneId);
        var entry = task.MyDayEntries.SingleOrDefault(candidate =>
            string.Equals(
                candidate.UserId,
                userId,
                StringComparison.Ordinal)
            && candidate.LocalDate == today);
        var now = timeProvider.GetUtcNow();

        if (isInMyDay && entry is null)
        {
            await AddToMyDayAsync(
                dbContext,
                task,
                userId,
                today,
                now,
                cancellationToken);
        }
        else if (!isInMyDay && entry is not null)
        {
            dbContext.MyDayEntries.Remove(entry);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<WorkspaceTask> RestoreTaskAsync(
        string userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory
            .CreateDbContextAsync(cancellationToken);
        var task = await dbContext.TaskItems
            .IgnoreQueryFilters()
            .Include(static item => item.TaskList)
                .ThenInclude(static list => list.Workspace)
            .Include(static item => item.Steps)
            .Include(item => item.UserStates.Where(state => state.UserId == userId))
            .Include(item => item.MyDayEntries.Where(entry => entry.UserId == userId))
            .SingleAsync(
                item => item.Id == taskId
                    && item.TaskList.Workspace.OwnerUserId == userId,
                cancellationToken);
        task.DeletedAtUtc = null;
        task.UpdatedAtUtc = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToWorkspaceTask(
            task,
            GetLocalDate(task.TaskList.Workspace.TimeZoneId),
            userId);
    }

    private static Task<Workspace> GetWorkspaceAsync(
        ApplicationDbContext dbContext,
        string userId,
        CancellationToken cancellationToken) =>
        dbContext.Workspaces
            .AsNoTracking()
            .SingleAsync(
                workspace => workspace.OwnerUserId == userId,
                cancellationToken);

    private static Task<Workspace> GetTrackedWorkspaceAsync(
        ApplicationDbContext dbContext,
        string userId,
        CancellationToken cancellationToken) =>
        dbContext.Workspaces.SingleAsync(
            workspace => workspace.OwnerUserId == userId,
            cancellationToken);

    private static Task<TaskList> GetListAsync(
        ApplicationDbContext dbContext,
        string userId,
        Guid listId,
        CancellationToken cancellationToken) =>
        dbContext.TaskLists
            .Include(static list => list.Workspace)
            .SingleAsync(
                list => list.Id == listId
                    && list.Workspace.OwnerUserId == userId,
                cancellationToken);

    private static Task<TaskItem> GetTaskAsync(
        ApplicationDbContext dbContext,
        string userId,
        Guid taskId,
        CancellationToken cancellationToken) =>
        dbContext.TaskItems
            .Include(static task => task.TaskList)
                .ThenInclude(static list => list.Workspace)
            .Include(static task => task.Steps)
            .Include(task => task.UserStates.Where(state => state.UserId == userId))
            .Include(task => task.MyDayEntries.Where(entry => entry.UserId == userId))
            .SingleAsync(
                task => task.Id == taskId
                    && task.TaskList.Workspace.OwnerUserId == userId,
                cancellationToken);

    private static async Task<int> GetNextTaskPositionAsync(
        ApplicationDbContext dbContext,
        Guid listId,
        CancellationToken cancellationToken)
    {
        var lastTask = await dbContext.TaskItems
            .AsNoTracking()
            .Where(task => task.TaskListId == listId)
            .OrderByDescending(static task => task.Position)
            .FirstOrDefaultAsync(cancellationToken);
        return (lastTask?.Position ?? -1) + 1;
    }

    private static async Task<int> GetNextListPositionAsync(
        ApplicationDbContext dbContext,
        string userId,
        CancellationToken cancellationToken)
    {
        var lastMembership = await dbContext.TaskListMembers
            .AsNoTracking()
            .Where(member => member.UserId == userId)
            .OrderByDescending(static member => member.Position)
            .FirstOrDefaultAsync(cancellationToken);
        return (lastMembership?.Position ?? -1) + 1;
    }

    private static async Task AddToMyDayAsync(
        ApplicationDbContext dbContext,
        TaskItem task,
        string userId,
        DateOnly localDate,
        DateTimeOffset addedAtUtc,
        CancellationToken cancellationToken)
    {
        var lastEntry = await dbContext.MyDayEntries
            .AsNoTracking()
            .Where(entry =>
                entry.UserId == userId
                && entry.LocalDate == localDate)
            .OrderByDescending(static entry => entry.Position)
            .FirstOrDefaultAsync(cancellationToken);
        task.MyDayEntries.Add(new MyDayEntry
        {
            UserId = userId,
            LocalDate = localDate,
            Position = (lastEntry?.Position ?? -1) + 1,
            AddedAtUtc = addedAtUtc,
            TaskItem = task,
        });
    }

    private static void UpdateSteps(
        ApplicationDbContext dbContext,
        TaskItem task,
        IReadOnlyList<UpdateWorkspaceTaskStep> requestedSteps,
        DateTimeOffset updatedAtUtc,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var existingSteps = task.Steps.ToDictionary(static step => step.Id);
        var retainedStepIds = new HashSet<Guid>();
        foreach (var (requestedStep, position) in requestedSteps.Select(
                     static (step, position) => (step, position)))
        {
            var existingStep = requestedStep.Id is Guid stepId
                && existingSteps.TryGetValue(stepId, out var foundStep)
                    ? foundStep
                    : null;
            if (existingStep is null)
            {
                task.Steps.Add(new TaskStep
                {
                    Title = requestedStep.Title.Trim(),
                    Position = position,
                    CompletedAtUtc = requestedStep.IsCompleted
                        ? updatedAtUtc
                        : null,
                    TaskItem = task,
                });
                continue;
            }

            existingStep.Title = requestedStep.Title.Trim();
            existingStep.Position = position;
            existingStep.CompletedAtUtc = requestedStep.IsCompleted
                ? existingStep.CompletedAtUtc ?? updatedAtUtc
                : null;
            retainedStepIds.Add(existingStep.Id);
        }

        foreach (var removedStep in existingSteps.Values
                     .Where(step => !retainedStepIds.Contains(step.Id)))
        {
            dbContext.TaskSteps.Remove(removedStep);
        }
    }

    private DateOnly GetLocalDate(string timeZoneId)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var localTime = TimeZoneInfo.ConvertTime(
            timeProvider.GetUtcNow(),
            timeZone);
        return DateOnly.FromDateTime(localTime.DateTime);
    }

    private static WorkspaceTask ToWorkspaceTask(
        TaskItem task,
        DateOnly today,
        string userId) =>
        new(
            task.Id,
            task.TaskListId,
            task.Title,
            GetDueLabel(task, today),
            today,
            task.TaskList.Workspace.TimeZoneId,
            task.DueOn,
            task.DueTime,
            task.DueTimeZoneId,
            task.CompletedAtUtc is not null,
            task.UserStates.Any(state =>
                string.Equals(
                    state.UserId,
                    userId,
                    StringComparison.Ordinal)
                && state.IsImportant),
            task.MyDayEntries.Any(entry =>
                string.Equals(
                    entry.UserId,
                    userId,
                    StringComparison.Ordinal)
                && entry.LocalDate == today),
            task.Steps
                .OrderBy(static step => step.Position)
                .Select(static step => new WorkspaceTaskStep(
                    step.Id,
                    step.Title,
                    step.CompletedAtUtc is not null))
                .ToArray(),
            task.Notes ?? string.Empty);

    private static string ValidateListName(string? name)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length is 0)
        {
            throw new ArgumentException("List name is required.", nameof(name));
        }

        return trimmedName;
    }

    private static string GetDueLabel(TaskItem task, DateOnly today)
    {
        if (task.DueOn is not DateOnly dueDate)
        {
            return string.Empty;
        }

        if (dueDate < today)
        {
            return "Overdue";
        }

        if (dueDate == today)
        {
            return task.DueTime is TimeOnly dueTime
                ? $"Today, {new DateTime(2000, 1, 1, dueTime.Hour, dueTime.Minute, 0).ToString("h:mm tt", CultureInfo.CurrentCulture)}"
                : "Today";
        }

        if (dueDate == today.AddDays(1))
        {
            return "Tomorrow";
        }

        return dueDate.ToString("MMMM d", CultureInfo.CurrentCulture);
    }
}
