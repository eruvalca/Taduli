using Microsoft.AspNetCore.Components;

namespace Taduli.Client;

public sealed partial class RedirectToLogin(NavigationManager navigationManager)
{
    protected override void OnInitialized()
    {
        navigationManager.NavigateTo(
            $"Account/Login?returnUrl={Uri.EscapeDataString(navigationManager.Uri)}",
            forceLoad: true);
    }
}
