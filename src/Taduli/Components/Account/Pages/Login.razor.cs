using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Taduli.Components.Account.Pages;

public sealed partial class Login
{
    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? _message { get; set; }

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }
}
