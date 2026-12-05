using Microsoft.AspNetCore.Components;

namespace Taduli.Components.Account.Pages;

public sealed partial class Register
{
    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }
}
