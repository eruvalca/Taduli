namespace Taduli.SharedKernel.Workspaces;

public sealed record class WorkspaceList(
    Guid Id,
    string Name,
    bool IsDefault);
