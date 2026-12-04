using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages.Manage;

public sealed partial class ExternalLogins(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IUserStore<ApplicationUser> userStore,
    IdentityRedirectManager redirectManager)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly IUserStore<ApplicationUser> _userStore = userStore;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    public const string LinkLoginCallbackAction = "LinkLoginCallback";

    private string? _message;
    private ApplicationUser? _user;
    private IList<UserLoginInfo>? _currentLogins;
    private IList<AuthenticationScheme>? _otherLogins;
    private bool _showRemoveButton;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    [SupplyParameterFromForm]
    private string? LoginProvider { get; set; }

    [SupplyParameterFromForm]
    private string? ProviderKey { get; set; }

    [SupplyParameterFromQuery]
    private string? Action { get; set; }

    protected override async Task OnInitializedAsync()
    {
        _message = IdentityStatusMessage;
        IdentityStatusMessage = null;

        _user = await _userManager.GetUserAsync(HttpContext.User);
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        _currentLogins = await _userManager.GetLoginsAsync(_user);
        _otherLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync())
            .Where(auth => _currentLogins.All(ul => !string.Equals(auth.Name, ul.LoginProvider, StringComparison.Ordinal)))
            .ToList();

        string? passwordHash = null;
        if (_userStore is IUserPasswordStore<ApplicationUser> userPasswordStore)
        {
            passwordHash = await userPasswordStore.GetPasswordHashAsync(_user, HttpContext.RequestAborted);
        }

        _showRemoveButton = passwordHash is not null || _currentLogins.Count > 1;

        if (HttpMethods.IsGet(HttpContext.Request.Method) &&
            string.Equals(Action, LinkLoginCallbackAction, StringComparison.Ordinal))
        {
            await OnGetLinkLoginCallbackAsync();
        }
    }

    private async Task OnSubmitAsync()
    {
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        var result = await _userManager.RemoveLoginAsync(
            _user,
            LoginProvider ?? string.Empty,
            ProviderKey ?? string.Empty);
        if (!result.Succeeded)
        {
            IdentityStatusMessage = "Error: The external login was not removed.";
            _redirectManager.RedirectToCurrentPage();
        }
        else
        {
            await _signInManager.RefreshSignInAsync(_user);
            IdentityStatusMessage = "The external login was removed.";
            _redirectManager.RedirectToCurrentPage();
        }
    }

    private async Task OnGetLinkLoginCallbackAsync()
    {
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        var userId = await _userManager.GetUserIdAsync(_user);
        var info = await _signInManager.GetExternalLoginInfoAsync(userId);
        if (info is null)
        {
            IdentityStatusMessage = "Error: Could not load external login info.";
            _redirectManager.RedirectToCurrentPage();
            return;
        }

        var result = await _userManager.AddLoginAsync(_user, info);
        if (result.Succeeded)
        {
            // Clear the existing external cookie to ensure a clean login process
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            IdentityStatusMessage = "The external login was added.";
            _redirectManager.RedirectToCurrentPage();
        }
        else
        {
            IdentityStatusMessage = "Error: The external login was not added. External logins can only be associated with one account.";
            _redirectManager.RedirectToCurrentPage();
        }
    }
}
