using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Taduli.Features.Account.Pages;

public sealed partial class Login
{
    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? _message { get; set; }

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    [SupplyParameterFromQuery(Name = "state")]
    private string? State { get; set; }

    private bool IsCanceled =>
        StateEquals("canceled")
        || ContainsMessage("access_denied", "cancelled", "canceled");

    private bool IsUnsupportedAccount =>
        StateEquals("unsupported")
        || ContainsMessage("unsupported", "work or school", "tenant");

    private bool IsSignInAgain =>
        StateEquals("retry")
        || StateEquals("signin-again")
        || ContainsMessage("sign in again", "session expired", "expired");

    private string StateClass =>
        IsCanceled
            ? "canceled"
            : IsUnsupportedAccount
                ? "unsupported"
                : IsSignInAgain
                    ? "retry"
                    : "failed";

    private string StateTitle =>
        IsCanceled
            ? "Sign-in canceled"
            : IsUnsupportedAccount
                ? "This account isn't supported"
                : IsSignInAgain
                    ? "Sign in again"
                    : "We couldn't sign you in";

    private string StateDescription =>
        IsCanceled
            ? "You can return to Microsoft and try again whenever you're ready."
            : IsUnsupportedAccount
                ? "Use a personal Microsoft account. Work or school accounts aren't supported."
                : IsSignInAgain
                    ? "Your sign-in session ended. Sign in again to continue."
                    : "Check your connection, then try signing in with Microsoft again.";

    private bool ContainsMessage(params string[] values)
    {
        if (string.IsNullOrWhiteSpace(_message))
        {
            return false;
        }

        return values.Any(value =>
            _message.Contains(value, StringComparison.OrdinalIgnoreCase));
    }

    private bool StateEquals(string value) =>
        string.Equals(State, value, StringComparison.OrdinalIgnoreCase);
}
