using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages.Manage;

public sealed partial class Disable2fa(
    UserManager<ApplicationUser> userManager,
    IdentityRedirectManager redirectManager,
    ILogger<Disable2fa> logger)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private readonly ILogger<Disable2fa> _logger = logger;
    private ApplicationUser? _user;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        _ = IdentityStatusMessage;
        IdentityStatusMessage = null;

        _user = await _userManager.GetUserAsync(HttpContext.User);
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        if (HttpMethods.IsGet(HttpContext.Request.Method) && !await _userManager.GetTwoFactorEnabledAsync(_user))
        {
            throw new InvalidOperationException("Cannot disable 2FA for user as it's not currently enabled.");
        }
    }

    private async Task OnSubmitAsync()
    {
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        var disable2faResult = await _userManager.SetTwoFactorEnabledAsync(_user, enabled: false);
        if (!disable2faResult.Succeeded)
        {
            throw new InvalidOperationException("Unexpected error occurred disabling 2FA.");
        }

        var userId = await _userManager.GetUserIdAsync(_user);
        LogTwoFactorDisabled(_logger, userId);
        IdentityStatusMessage = "2fa has been disabled. You can reenable 2fa when you setup an authenticator app";
        _redirectManager.RedirectTo("Account/Manage/TwoFactorAuthentication");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User with ID '{UserId}' has disabled 2fa.")]
    private static partial void LogTwoFactorDisabled(ILogger logger, string userId);
}
