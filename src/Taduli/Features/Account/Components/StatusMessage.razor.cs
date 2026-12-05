using Microsoft.AspNetCore.Components;

namespace Taduli.Features.Account.Components;

public sealed partial class StatusMessage
{
    [Parameter]
    public string? Message { get; set; }
}
