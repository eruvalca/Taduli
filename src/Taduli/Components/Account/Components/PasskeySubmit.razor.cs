using Microsoft.AspNetCore.Components;

namespace Taduli.Components.Account.Components;

public sealed partial class PasskeySubmit
{
    [Parameter]
    [EditorRequired]
    public PasskeyOperation Operation { get; set; }

    [Parameter]
    [EditorRequired]
    public string Name { get; set; } = string.Empty;

    [Parameter]
    public string? EmailName { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

#pragma warning disable CA2227
    [Parameter(CaptureUnmatchedValues = true)]
    public IDictionary<string, object>? AdditionalAttributes { get; set; }
#pragma warning restore CA2227
}
