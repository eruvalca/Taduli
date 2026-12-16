namespace Taduli.SharedKernel.Workspaces;

public sealed record class WorkspaceTaskStep(
    Guid Id,
    string Title,
    bool IsCompleted);
