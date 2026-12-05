using Microsoft.AspNetCore.Components;

namespace Taduli.Features.Account.Pages;

public sealed partial class Register
{
    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }
}
