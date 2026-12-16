namespace Taduli.SharedKernel.Workspaces;

public sealed record class CreateWorkspaceTaskRequest(
    Guid ListId,
    string Title,
    bool AddToMyDay);
