using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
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

    public async Task<WorkspaceTask> CreateTaskAsync(
        CreateWorkspaceTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        return await _workspaceRepository.CreateTaskAsync(
            userId,
            request,
            cancellationToken);
    }

    public async Task<WorkspaceTask> UpdateTaskAsync(
        Guid taskId,
        UpdateWorkspaceTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        return await _workspaceRepository.UpdateTaskAsync(
            userId,
            taskId,
            request,
            cancellationToken);
    }

    public async Task DeleteTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        await _workspaceRepository.DeleteTaskAsync(
            userId,
            taskId,
            cancellationToken);
    }

    public async Task SetTaskInMyDayAsync(
        Guid taskId,
        bool isInMyDay,
        CancellationToken cancellationToken = default)
    {
        var userId = await GetRequiredUserIdAsync();
        await _workspaceRepository.SetTaskInMyDayAsync(
            userId,
            taskId,
            isInMyDay,
            cancellationToken);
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

    public void Dispose() =>
        _authenticationStateProvider.AuthenticationStateChanged -=
            HandleAuthenticationStateChanged;
}
