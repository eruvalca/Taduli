using System.Security.Claims;
using Taduli.SharedKernel.Workspaces;

namespace Taduli.Features.Workspaces;

internal static class WorkspaceEndpointRouteBuilderExtensions
{
    public static RouteGroupBuilder MapWorkspaceEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints.MapGroup(WorkspaceDataApi.WorkspacePath);
        group.MapGet(string.Empty, GetWorkspaceAsync);
        group.MapPost("/lists", CreateListAsync);
        group.MapPut("/lists/{listId:guid}", UpdateListAsync);
        group.MapDelete("/lists/{listId:guid}", DeleteListAsync);
        group.MapPost("/tasks", CreateTaskAsync);
        group.MapPut("/tasks/{taskId:guid}", UpdateTaskAsync);
        group.MapDelete("/tasks/{taskId:guid}", DeleteTaskAsync);
        group.MapPost("/tasks/{taskId:guid}/restore", RestoreTaskAsync);
        group.MapPost("/tasks/{taskId:guid}/my-day", AddTaskToMyDayAsync);
        group.MapDelete("/tasks/{taskId:guid}/my-day", RemoveTaskFromMyDayAsync);
        return group;
    }

    private static async Task<IResult> GetWorkspaceAsync(
        HttpContext httpContext,
        WorkspaceRepository workspaceRepository,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext.User);
        return userId is null
            ? Results.Unauthorized()
            : Results.Ok(
                await workspaceRepository.GetWorkspaceAsync(
                    userId,
                    cancellationToken));
    }

    private static async Task<IResult> CreateTaskAsync(
        HttpContext httpContext,
        CreateWorkspaceTaskRequest request,
        WorkspaceRepository workspaceRepository,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext.User);
        return userId is null
            ? Results.Unauthorized()
            : Results.Ok(
                await workspaceRepository.CreateTaskAsync(
                    userId,
                    request,
                    cancellationToken));
    }

    private static async Task<IResult> CreateListAsync(
        HttpContext httpContext,
        CreateWorkspaceListRequest request,
        WorkspaceRepository workspaceRepository,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext.User);
        return userId is null
            ? Results.Unauthorized()
            : Results.Ok(
                await workspaceRepository.CreateListAsync(
                    userId,
                    request,
                    cancellationToken));
    }

    private static async Task<IResult> UpdateListAsync(
        HttpContext httpContext,
        Guid listId,
        UpdateWorkspaceListRequest request,
        WorkspaceRepository workspaceRepository,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext.User);
        return userId is null
            ? Results.Unauthorized()
            : Results.Ok(
                await workspaceRepository.UpdateListAsync(
                    userId,
                    listId,
                    request,
                    cancellationToken));
    }

    private static async Task<IResult> DeleteListAsync(
        HttpContext httpContext,
        Guid listId,
        WorkspaceRepository workspaceRepository,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext.User);
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        await workspaceRepository.DeleteListAsync(
            userId,
            listId,
            cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> UpdateTaskAsync(
        HttpContext httpContext,
        Guid taskId,
        UpdateWorkspaceTaskRequest request,
        WorkspaceRepository workspaceRepository,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext.User);
        return userId is null
            ? Results.Unauthorized()
            : Results.Ok(
                await workspaceRepository.UpdateTaskAsync(
                    userId,
                    taskId,
                    request,
                    cancellationToken));
    }

    private static async Task<IResult> DeleteTaskAsync(
        HttpContext httpContext,
        Guid taskId,
        WorkspaceRepository workspaceRepository,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext.User);
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        await workspaceRepository.DeleteTaskAsync(
            userId,
            taskId,
            cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> RestoreTaskAsync(
        HttpContext httpContext,
        Guid taskId,
        WorkspaceRepository workspaceRepository,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext.User);
        return userId is null
            ? Results.Unauthorized()
            : Results.Ok(
                await workspaceRepository.RestoreTaskAsync(
                    userId,
                    taskId,
                    cancellationToken));
    }

    private static Task<IResult> AddTaskToMyDayAsync(
        HttpContext httpContext,
        Guid taskId,
        WorkspaceRepository workspaceRepository,
        CancellationToken cancellationToken) =>
        SetTaskInMyDayAsync(
            httpContext,
            taskId,
            isInMyDay: true,
            workspaceRepository,
            cancellationToken);

    private static Task<IResult> RemoveTaskFromMyDayAsync(
        HttpContext httpContext,
        Guid taskId,
        WorkspaceRepository workspaceRepository,
        CancellationToken cancellationToken) =>
        SetTaskInMyDayAsync(
            httpContext,
            taskId,
            isInMyDay: false,
            workspaceRepository,
            cancellationToken);

    private static async Task<IResult> SetTaskInMyDayAsync(
        HttpContext httpContext,
        Guid taskId,
        bool isInMyDay,
        WorkspaceRepository workspaceRepository,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(httpContext.User);
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        await workspaceRepository.SetTaskInMyDayAsync(
            userId,
            taskId,
            isInMyDay,
            cancellationToken);
        return Results.NoContent();
    }

    private static string? GetUserId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated is true
            ? user.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;
}
