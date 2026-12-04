using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages.Manage;

public sealed partial class GenerateRecoveryCodes(
    UserManager<ApplicationUser> userManager,
    IdentityRedirectManager redirectManager,
    ILogger<GenerateRecoveryCodes> logger)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private readonly ILogger<GenerateRecoveryCodes> _logger = logger;
    private string? _message;
    private ApplicationUser? _user;
    private IEnumerable<string>? _recoveryCodes;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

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

        var isTwoFactorEnabled = await _userManager.GetTwoFactorEnabledAsync(_user);
        if (!isTwoFactorEnabled)
        {
            throw new InvalidOperationException("Cannot generate recovery codes for user because they do not have 2FA enabled.");
        }
    }

    private async Task OnSubmitAsync()
    {
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        var userId = await _userManager.GetUserIdAsync(_user);
        _recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(_user, 10);
        _message = "You have generated new recovery codes.";

        LogRecoveryCodesGenerated(_logger, userId);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User with ID '{UserId}' has generated new 2FA recovery codes.")]
    private static partial void LogRecoveryCodesGenerated(ILogger logger, string userId);
}
