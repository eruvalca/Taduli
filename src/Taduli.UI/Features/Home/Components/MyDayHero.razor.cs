using Microsoft.AspNetCore.Components;

namespace Taduli.UI.Features.Home.Components;

public sealed partial class MyDayHero
{
    [Parameter]
    [EditorRequired]
    public string DateLabel { get; set; } = string.Empty;
}
