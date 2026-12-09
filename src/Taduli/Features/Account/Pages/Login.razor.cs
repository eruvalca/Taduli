using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Taduli.Features.Account.Pages;

public sealed partial class Login
{
    private string? _displayMessage;

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? _message { get; set; }

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    [SupplyParameterFromQuery(Name = "state")]
    private string? State { get; set; }

    protected override void OnInitialized()
    {
        _displayMessage = _message;
        _message = null;
    }

    private bool IsCanceled =>
        StateEquals("canceled")
        || ContainsMessage("access_denied", "cancelled", "canceled");

    private bool IsUnsupportedAccount =>
        StateEquals("unsupported")
        || ContainsMessage("work or school", "account type is not supported", "AADSTS50020");

    private bool IsSignInAgain =>
        StateEquals("retry")
        || StateEquals("signin-again")
        || ContainsMessage("sign in again", "session expired", "expired");

    private bool IsAccountConflict =>
        StateEquals("account-conflict")
        || ContainsMessage("already associated", "original provider");

    private bool HasSignInState =>
        _displayMessage is not null
        || IsCanceled
        || IsUnsupportedAccount
        || IsSignInAgain
        || IsAccountConflict
        || StateEquals("failed");

    private string StateClass =>
        IsCanceled
            ? "canceled"
            : IsUnsupportedAccount
                ? "unsupported"
                : IsSignInAgain
                    ? "retry"
                    : IsAccountConflict
                        ? "conflict"
                        : "failed";

    private string StateTitle =>
        IsCanceled
            ? "Sign-in canceled"
            : IsUnsupportedAccount
                ? "This account isn't supported"
                : IsSignInAgain
                    ? "Sign in again"
                    : IsAccountConflict
                        ? "This account is already linked"
                        : "We couldn't sign you in";

    private string StateDescription =>
        IsCanceled
            ? "You can return to Microsoft and try again whenever you're ready."
            : IsUnsupportedAccount
                ? "Use a personal Microsoft account. Work or school accounts aren't supported."
                : IsSignInAgain
                    ? "Your sign-in session ended. Sign in again to continue."
                    : IsAccountConflict || _displayMessage is not null
                        ? _displayMessage ?? string.Empty
                        : "Check your connection, then try signing in with Microsoft again.";

    private bool ContainsMessage(params string[] values)
    {
        if (string.IsNullOrWhiteSpace(_displayMessage))
        {
            return false;
        }

        return values.Any(value =>
            _displayMessage.Contains(value, StringComparison.OrdinalIgnoreCase));
    }

    private bool StateEquals(string value) =>
        string.Equals(State, value, StringComparison.OrdinalIgnoreCase);
}
