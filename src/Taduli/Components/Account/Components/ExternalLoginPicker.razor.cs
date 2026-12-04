using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Components;

public sealed partial class ExternalLoginPicker(SignInManager<ApplicationUser> signInManager)
{
#pragma warning disable IDE1006
    private AuthenticationScheme[] externalLogins = [];
#pragma warning restore IDE1006

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    protected override async Task OnInitializedAsync()
    {
        externalLogins = (await signInManager.GetExternalAuthenticationSchemesAsync()).ToArray();
    }
}
