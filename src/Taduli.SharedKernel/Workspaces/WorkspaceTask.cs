namespace Taduli.SharedKernel.Workspaces;

public sealed record class WorkspaceTask(
    Guid Id,
    Guid ListId,
    string Title,
    string DueLabel,
    DateOnly WorkspaceTodayOn,
    string WorkspaceTimeZoneId,
    DateOnly? DueOn,
    TimeOnly? DueTime,
    string? DueTimeZoneId,
    bool IsCompleted,
    bool IsImportant,
    bool IsInMyDay,
    IReadOnlyList<WorkspaceTaskStep> Steps,
    string Notes);
