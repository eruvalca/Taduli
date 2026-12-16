namespace Taduli.SharedKernel.Workspaces;

public interface IWorkspaceDataService
{
    Task<WorkspaceSnapshot?> GetWorkspaceAsync(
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

    Task SetTaskInMyDayAsync(
        Guid taskId,
        bool isInMyDay,
        CancellationToken cancellationToken = default);
}
