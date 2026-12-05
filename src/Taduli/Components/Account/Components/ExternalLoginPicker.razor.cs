using Microsoft.AspNetCore.Components;

namespace Taduli.Components.Account.Components;

public sealed partial class ExternalLoginPicker
{
    [Parameter]
    public string? ReturnPath { get; set; }
}
