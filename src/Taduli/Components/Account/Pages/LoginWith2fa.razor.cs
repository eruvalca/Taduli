using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages;

public sealed partial class LoginWith2fa(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IdentityRedirectManager redirectManager,
    ILogger<LoginWith2fa> logger)
{
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private readonly ILogger<LoginWith2fa> _logger = logger;
    private string? _message;
    private ApplicationUser _user = new();

    [SupplyParameterFromForm]
#pragma warning disable BL0008
    private InputModel Input { get; set; } = new();
#pragma warning restore BL0008

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    [SupplyParameterFromQuery]
    private bool RememberMe { get; set; }

    protected override async Task OnInitializedAsync()
    {
        // Ensure the user has gone through the username & password screen first
        _user = await _signInManager.GetTwoFactorAuthenticationUserAsync() ??
            throw new InvalidOperationException("Unable to load two-factor authentication user.");
    }

    private async Task OnValidSubmitAsync()
    {
        if (string.IsNullOrEmpty(Input.TwoFactorCode))
        {
            return;
        }

        var authenticatorCode = Input.TwoFactorCode.Replace(" ", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal);
        var result = await _signInManager.TwoFactorAuthenticatorSignInAsync(authenticatorCode, RememberMe, Input.RememberMachine);
        var userId = await _userManager.GetUserIdAsync(_user);

        if (result.Succeeded)
        {
            LogUserLoggedIn(_logger, userId);
            _redirectManager.RedirectTo(ReturnUrl);
        }
        else if (result.IsLockedOut)
        {
            LogUserLockedOut(_logger, userId);
            _redirectManager.RedirectTo("Account/Lockout");
        }
        else
        {
            LogInvalidCode(_logger, userId);
            _message = "Error: Invalid authenticator code.";
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User with ID '{UserId}' logged in with 2fa.")]
    private static partial void LogUserLoggedIn(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User with ID '{UserId}' account locked out.")]
    private static partial void LogUserLockedOut(ILogger logger, string userId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Invalid authenticator code entered for user with ID '{UserId}'.")]
    private static partial void LogInvalidCode(ILogger logger, string userId);

    private sealed class InputModel
    {
        [Required]
        [StringLength(7, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
        [DataType(DataType.Text)]
        [Display(Name = "Authenticator code")]
        public string? TwoFactorCode { get; set; }

        [Display(Name = "Remember this machine")]
        public bool RememberMachine { get; set; }
    }
}
