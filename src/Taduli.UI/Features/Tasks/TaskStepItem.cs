namespace Taduli.UI.Features.Tasks;

public sealed record class TaskStepItem(
    int Id,
    string Title,
    bool IsCompleted = false,
    Guid? SourceId = null);
