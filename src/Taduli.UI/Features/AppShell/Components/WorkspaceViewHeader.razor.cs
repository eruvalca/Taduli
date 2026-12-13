using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;

namespace Taduli.UI.Features.AppShell.Components;

public sealed partial class WorkspaceViewHeader
{
    [Parameter]
    [EditorRequired]
    public string TitleId { get; set; } = "workspace-view-title";

    [Parameter]
    [EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter]
    public string Eyebrow { get; set; } = string.Empty;

    [Parameter]
    public string Description { get; set; } = string.Empty;

    [Parameter]
    public Icon? Value { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
