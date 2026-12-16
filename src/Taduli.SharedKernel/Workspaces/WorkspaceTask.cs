namespace Taduli.SharedKernel.Workspaces;

public sealed record class WorkspaceTask(
    Guid Id,
    Guid ListId,
    string Title,
    string DueLabel,
    bool IsCompleted,
    bool IsImportant,
    bool IsInMyDay,
    IReadOnlyList<WorkspaceTaskStep> Steps,
    string Notes);
