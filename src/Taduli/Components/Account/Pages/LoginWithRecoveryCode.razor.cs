using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages;

public sealed partial class LoginWithRecoveryCode(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IdentityRedirectManager redirectManager,
    ILogger<LoginWithRecoveryCode> logger)
{
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private readonly ILogger<LoginWithRecoveryCode> _logger = logger;
    private string? _message;
    private ApplicationUser _user = new();

    [SupplyParameterFromForm]
#pragma warning disable BL0008
    private InputModel Input { get; set; } = new();
#pragma warning restore BL0008

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    protected override async Task OnInitializedAsync()
    {
        // Ensure the user has gone through the username & password screen first
        _user = await _signInManager.GetTwoFactorAuthenticationUserAsync() ??
            throw new InvalidOperationException("Unable to load two-factor authentication user.");
    }

    private async Task OnValidSubmitAsync()
    {
        var recoveryCode = Input.RecoveryCode.Replace(" ", string.Empty, StringComparison.Ordinal);

        var result = await _signInManager.TwoFactorRecoveryCodeSignInAsync(recoveryCode);

        var userId = await _userManager.GetUserIdAsync(_user);

        if (result.Succeeded)
        {
            LogUserLoggedIn(_logger, userId);
            _redirectManager.RedirectTo(ReturnUrl);
        }
        else if (result.IsLockedOut)
        {
            LogUserLockedOut(_logger);
            _redirectManager.RedirectTo("Account/Lockout");
        }
        else
        {
            LogInvalidCode(_logger, userId);
            _message = "Error: Invalid recovery code entered.";
        }
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "User with ID '{UserId}' logged in with a recovery code.")]
    private static partial void LogUserLoggedIn(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User account locked out.")]
    private static partial void LogUserLockedOut(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Invalid recovery code entered for user with ID '{UserId}' ")]
    private static partial void LogInvalidCode(ILogger logger, string userId);

    private sealed class InputModel
    {
        [Required]
        [DataType(DataType.Text)]
        [Display(Name = "Recovery Code")]
        public string RecoveryCode { get; set; } = "";
    }
}
