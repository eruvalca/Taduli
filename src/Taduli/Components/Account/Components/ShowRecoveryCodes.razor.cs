using Microsoft.AspNetCore.Components;

namespace Taduli.Components.Account.Components;

public sealed partial class ShowRecoveryCodes
{
#pragma warning disable CA1819
    [Parameter]
    public string[] RecoveryCodes { get; set; } = [];
#pragma warning restore CA1819

    [Parameter]
    public string? StatusMessage { get; set; }
}
