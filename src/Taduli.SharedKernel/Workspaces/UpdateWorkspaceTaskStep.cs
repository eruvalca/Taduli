namespace Taduli.SharedKernel.Workspaces;

public sealed record class UpdateWorkspaceTaskStep(
    Guid? Id,
    string Title,
    bool IsCompleted);
