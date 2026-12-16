namespace Taduli.SharedKernel.Workspaces;

public sealed record class WorkspaceSnapshot(
    IReadOnlyList<WorkspaceList> Lists,
    IReadOnlyList<WorkspaceTask> Tasks);
