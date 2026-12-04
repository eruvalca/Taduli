using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages.Manage;

public sealed partial class ResetAuthenticator(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IdentityRedirectManager redirectManager,
    ILogger<ResetAuthenticator> logger)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private readonly ILogger<ResetAuthenticator> _logger = logger;
    private string? _message;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    protected override void OnInitialized()
    {
        _message = IdentityStatusMessage;
        IdentityStatusMessage = null;
    }

    private async Task OnSubmitAsync()
    {
        var user = await _userManager.GetUserAsync(HttpContext.User);
        if (user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        await _userManager.SetTwoFactorEnabledAsync(user, enabled: false);
        await _userManager.ResetAuthenticatorKeyAsync(user);
        var userId = await _userManager.GetUserIdAsync(user);
        LogAuthenticatorReset(_logger, userId);

        await _signInManager.RefreshSignInAsync(user);

        IdentityStatusMessage = "Your authenticator app key has been reset, you will need to configure your authenticator app using the new key.";
        _redirectManager.RedirectTo("Account/Manage/EnableAuthenticator");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User with ID '{UserId}' has reset their authentication app key.")]
    private static partial void LogAuthenticatorReset(ILogger logger, string userId);
}
