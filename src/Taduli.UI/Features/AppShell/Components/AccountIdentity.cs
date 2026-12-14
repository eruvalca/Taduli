using System.Security.Claims;
using Taduli.SharedKernel.Account;

namespace Taduli.UI.Features.AppShell.Components;

public static class AccountIdentity
{
    public static string GetDisplayName(ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var displayName = principal.FindFirst(AccountClaimTypes.DisplayName)?.Value;
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            return displayName;
        }

        var email = GetEmail(principal);
        return string.IsNullOrWhiteSpace(email) ? "Account" : email;
    }

    public static string GetEmail(ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var email = principal.FindFirst(ClaimTypes.Email)?.Value;
        if (!string.IsNullOrWhiteSpace(email))
        {
            return email;
        }

        return principal.Identity?.Name ?? string.Empty;
    }
}
