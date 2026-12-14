using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;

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

    private bool IsSignedOut =>
        StateEquals("signed-out");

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
        !IsSignedOut
        && (_displayMessage is not null
            || IsCanceled
            || IsUnsupportedAccount
            || IsSignInAgain
            || IsAccountConflict
            || StateEquals("failed"));

    private bool ShowNewUserMessage =>
        !IsSignedOut
        && !IsUnsupportedAccount
        && !IsSignInAgain;

    private string SignInHeading =>
        IsSignedOut
            ? "You’re signed out"
            : IsSignInAgain
                ? "Sign in again"
                : "Sign in to Taduli";

    private string SignInDescription =>
        IsSignedOut
            ? "Sign in with your personal Microsoft account to return to Taduli. Work or school accounts aren’t supported."
            : IsUnsupportedAccount
                ? "Only personal Microsoft accounts can sign in to Taduli."
                : IsSignInAgain
                    ? "Use the same personal Microsoft account to get back to your tasks."
                    : "Use a personal Microsoft account to sign in. Work or school accounts aren't supported.";

    private Icon StateIcon =>
        IsSignInAgain
            ? new Icons.Regular.Size20.Info()
            : new Icons.Regular.Size20.ErrorCircle();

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
                ? "Work or school account not supported"
                : IsSignInAgain
                    ? "Your session expired"
                    : IsAccountConflict
                        ? "This account is already linked"
                        : "We couldn't sign you in";

    private string StateDescription =>
        IsCanceled
            ? "You can return to Microsoft and try again whenever you're ready."
            : IsUnsupportedAccount
                ? "Try again and choose a personal Microsoft account when Microsoft asks."
                : IsSignInAgain
                    ? "Your saved tasks are still in your account."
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
