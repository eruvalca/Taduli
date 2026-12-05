using Microsoft.AspNetCore.Components;

namespace Taduli.UI.Features.AppShell;

public sealed partial class NavMenu(NavigationManager navigationManager)
{
    private string? _currentUrl;

    protected override void OnInitialized()
    {
        _currentUrl = navigationManager.ToBaseRelativePath(navigationManager.Uri);
    }
}
