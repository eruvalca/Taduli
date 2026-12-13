using Microsoft.AspNetCore.Components;

namespace Taduli.UI.Features.Search.Pages;

public sealed partial class Search
{
    [Parameter]
    [SupplyParameterFromQuery(Name = "q")]
    public string? Query { get; set; }
}
