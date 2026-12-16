namespace Taduli.SharedKernel.Workspaces;

public interface IWorkspaceDataService
{
    Task<WorkspaceSnapshot?> GetWorkspaceAsync(
        CancellationToken cancellationToken = default);

    Task<WorkspaceList> CreateListAsync(
        CreateWorkspaceListRequest request,
        CancellationToken cancellationToken = default);

    Task<WorkspaceList> UpdateListAsync(
        Guid listId,
        UpdateWorkspaceListRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteListAsync(
        Guid listId,
        CancellationToken cancellationToken = default);

    Task<WorkspaceTask> CreateTaskAsync(
        CreateWorkspaceTaskRequest request,
        CancellationToken cancellationToken = default);

    Task<WorkspaceTask> UpdateTaskAsync(
        Guid taskId,
        UpdateWorkspaceTaskRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task<WorkspaceTask> RestoreTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task SetTaskInMyDayAsync(
        Guid taskId,
        bool isInMyDay,
        CancellationToken cancellationToken = default);
}
