using Microsoft.AspNetCore.Components;

namespace Taduli.UI.Features.Home.Components;

public sealed partial class DailyProgress
{
    [Parameter]
    public int CompletedCount { get; set; }

    [Parameter]
    public int TotalCount { get; set; }

    private int Percentage =>
        TotalCount is 0
            ? 0
            : (CompletedCount * 100 + TotalCount / 2) / TotalCount;
}
