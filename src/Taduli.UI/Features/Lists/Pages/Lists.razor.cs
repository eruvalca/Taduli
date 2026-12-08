using Microsoft.AspNetCore.Components;

namespace Taduli.UI.Features.Lists.Pages;

public sealed partial class Lists
{
    [Parameter]
    public string? ListName { get; set; }

    private string PageTitleText =>
        string.IsNullOrWhiteSpace(ListName)
            ? "Lists"
            : char.ToUpperInvariant(ListName[0]) + ListName[1..];
}
