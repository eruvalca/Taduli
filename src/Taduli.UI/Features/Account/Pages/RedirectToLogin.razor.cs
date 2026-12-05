using Microsoft.AspNetCore.Components;

namespace Taduli.UI.Features.Account.Pages;

public sealed partial class RedirectToLogin(NavigationManager navigationManager)
{
    protected override void OnInitialized()
    {
        navigationManager.NavigateTo(
            $"Account/Login?returnUrl={Uri.EscapeDataString(navigationManager.Uri)}",
            forceLoad: true);
    }
}
