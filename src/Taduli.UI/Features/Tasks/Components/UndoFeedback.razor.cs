using Microsoft.AspNetCore.Components;

namespace Taduli.UI.Features.Tasks.Components;

public sealed partial class UndoFeedback
{
    [Parameter]
    [EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter]
    [EditorRequired]
    public string TaskTitle { get; set; } = string.Empty;

    [Parameter]
    public EventCallback OnUndo { get; set; }

    [Parameter]
    public string Class { get; set; } = string.Empty;

    private string RootClass =>
        string.IsNullOrWhiteSpace(Class)
            ? "undo-feedback"
            : $"undo-feedback {Class}";

    private Task NotifyUndoAsync() => OnUndo.InvokeAsync();
}
