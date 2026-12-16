using System.Data.Common;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using Taduli.SharedKernel.Workspaces;

namespace Taduli.Features.Workspaces;

internal sealed class ServerWorkspaceDataService
    : IWorkspaceDataService, IDisposable
{
    private readonly AuthenticationStateProvider _authenticationStateProvider;
    private readonly WorkspaceRepository _workspaceRepository;
    private Task<AuthenticationState>? _authenticationStateTask;

    public ServerWorkspaceDataService(
        AuthenticationStateProvider authenticationStateProvider,
        WorkspaceRepository workspaceRepository)
    {
        _authenticationStateProvider = authenticationStateProvider;
        _workspaceRepository = workspaceRepository;
        _authenticationStateProvider.AuthenticationStateChanged +=
            HandleAuthenticationStateChanged;
    }

    public async Task<WorkspaceSnapshot?> GetWorkspaceAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = await GetUserIdAsync();
        return userId is null
            ? null
            : await _workspaceRepository.GetWorkspaceAsync(
                userId,
                cancellationToken);
    }

    public async Task<WorkspaceList> CreateListAsync(
        CreateWorkspaceListRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        return await ExecuteAsync(
            () => _workspaceRepository.CreateListAsync(
                userId,
                request,
                cancellationToken));
    }

    public async Task<WorkspaceList> UpdateListAsync(
        Guid listId,
        UpdateWorkspaceListRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        return await ExecuteAsync(
            () => _workspaceRepository.UpdateListAsync(
                userId,
                listId,
                request,
                cancellationToken));
    }

    public async Task DeleteListAsync(
        Guid listId,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        await ExecuteAsync(
            () => _workspaceRepository.DeleteListAsync(
                userId,
                listId,
                cancellationToken));
    }

    public async Task<WorkspaceTask> CreateTaskAsync(
        CreateWorkspaceTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        return await ExecuteAsync(
            () => _workspaceRepository.CreateTaskAsync(
                userId,
                request,
                cancellationToken));
    }

    public async Task<WorkspaceTask> UpdateTaskAsync(
        Guid taskId,
        UpdateWorkspaceTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        return await ExecuteAsync(
            () => _workspaceRepository.UpdateTaskAsync(
                userId,
                taskId,
                request,
                cancellationToken));
    }

    public async Task DeleteTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        await ExecuteAsync(
            () => _workspaceRepository.DeleteTaskAsync(
                userId,
                taskId,
                cancellationToken));
    }

    public async Task<WorkspaceTask> RestoreTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        return await ExecuteAsync(
            () => _workspaceRepository.RestoreTaskAsync(
                userId,
                taskId,
                cancellationToken));
    }

    public async Task SetTaskInMyDayAsync(
        Guid taskId,
        bool isInMyDay,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        await ExecuteAsync(
            () => _workspaceRepository.SetTaskInMyDayAsync(
                userId,
                taskId,
                isInMyDay,
                cancellationToken));
    }

    private async Task<string> GetRequiredUserIdAsync() =>
        await GetUserIdAsync()
        ?? throw new InvalidOperationException(
            "A workspace mutation requires an authenticated user.");

    private async Task<string?> GetUserIdAsync()
    {
        var authenticationState = await (
            _authenticationStateTask
            ?? _authenticationStateProvider.GetAuthenticationStateAsync());
        var user = authenticationState.User;
        return user.Identity?.IsAuthenticated is true
            ? user.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;
    }

    private void HandleAuthenticationStateChanged(
        Task<AuthenticationState> authenticationStateTask) =>
        _authenticationStateTask = authenticationStateTask;

    private static async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return await operation();
        }
        catch (DbUpdateException exception)
        {
            throw CreatePersistenceException(exception);
        }
        catch (DbException exception)
        {
            throw CreatePersistenceException(exception);
        }
        catch (InvalidOperationException exception)
        {
            throw CreatePersistenceException(exception);
        }
    }

    private static async Task ExecuteAsync(Func<Task> operation)
    {
        try
        {
            await operation();
        }
        catch (DbUpdateException exception)
        {
            throw CreatePersistenceException(exception);
        }
        catch (DbException exception)
        {
            throw CreatePersistenceException(exception);
        }
        catch (InvalidOperationException exception)
        {
            throw CreatePersistenceException(exception);
        }
    }

    private static WorkspacePersistenceException CreatePersistenceException(
        Exception exception) =>
        new(
            "The workspace could not be saved.",
            exception);

    public void Dispose() =>
        _authenticationStateProvider.AuthenticationStateChanged -=
            HandleAuthenticationStateChanged;
}
