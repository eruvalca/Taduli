using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages.Manage;

public sealed partial class TwoFactorAuthentication(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IdentityRedirectManager redirectManager)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private string? _message;
    private bool _canTrack;
    private bool _hasAuthenticator;
    private int _recoveryCodesLeft;
    private bool _is2faEnabled;
    private bool _isMachineRemembered;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        _message = IdentityStatusMessage;
        IdentityStatusMessage = null;

        var user = await _userManager.GetUserAsync(HttpContext.User);
        if (user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        _canTrack = HttpContext.Features.Get<ITrackingConsentFeature>()?.CanTrack ?? true;
        _hasAuthenticator = await _userManager.GetAuthenticatorKeyAsync(user) is not null;
        _is2faEnabled = await _userManager.GetTwoFactorEnabledAsync(user);
        _isMachineRemembered = await _signInManager.IsTwoFactorClientRememberedAsync(user);
        _recoveryCodesLeft = await _userManager.CountRecoveryCodesAsync(user);
    }

    private async Task OnSubmitForgetBrowserAsync()
    {
        await _signInManager.ForgetTwoFactorClientAsync();

        IdentityStatusMessage = "The current browser has been forgotten. When you login again from this browser you will be prompted for your 2fa code.";
        _redirectManager.RedirectToCurrentPage();
    }
}
