namespace Taduli.SharedKernel.Workspaces;

public sealed record class UpdateWorkspaceTaskRequest(
    Guid ListId,
    string Title,
    string Notes,
    bool IsCompleted,
    bool IsImportant,
    IReadOnlyList<UpdateWorkspaceTaskStep> Steps,
    DateOnly? DueOn,
    TimeOnly? DueTime,
    string? DueTimeZoneId);
