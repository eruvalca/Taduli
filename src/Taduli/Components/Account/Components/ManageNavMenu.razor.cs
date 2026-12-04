using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Components;

public sealed partial class ManageNavMenu(SignInManager<ApplicationUser> signInManager)
{
#pragma warning disable IDE1006
    private bool hasExternalLogins;
#pragma warning restore IDE1006

    protected override async Task OnInitializedAsync()
    {
        hasExternalLogins = (await signInManager.GetExternalAuthenticationSchemesAsync()).Any();
    }
}
