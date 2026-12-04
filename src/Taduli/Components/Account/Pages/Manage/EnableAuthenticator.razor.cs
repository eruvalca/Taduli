using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages.Manage;

public sealed partial class EnableAuthenticator(
    UserManager<ApplicationUser> userManager,
    UrlEncoder urlEncoder,
    IdentityRedirectManager redirectManager,
    ILogger<EnableAuthenticator> logger)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly UrlEncoder _urlEncoder = urlEncoder;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private readonly ILogger<EnableAuthenticator> _logger = logger;
    private static readonly CompositeFormat _authenticatorUriFormat =
        CompositeFormat.Parse("otpauth://totp/{0}:{1}?secret={2}&issuer={0}&digits=6");

    private string? _message;
    private ApplicationUser? _user;
    private string? _sharedKey;
    private string? _authenticatorUri;
    private IEnumerable<string>? _recoveryCodes;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

#pragma warning disable IDE0032 // The backing field is required to recover from framework-supplied null form state.
    private InputModel? _input;
#pragma warning restore IDE0032

    [SupplyParameterFromForm]
    private InputModel Input
    {
        get => _input ??= new();
        set => _input = value;
    }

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

        await LoadSharedKeyAndQrCodeUriAsync(_user);
    }

    private async Task OnValidSubmitAsync()
    {
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        // Strip spaces and hyphens
        var verificationCode = Input.Code
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);

        var is2faTokenValid = await _userManager.VerifyTwoFactorTokenAsync(
            _user, _userManager.Options.Tokens.AuthenticatorTokenProvider, verificationCode);

        if (!is2faTokenValid)
        {
            _message = "Error: Verification code is invalid.";
            return;
        }

        await _userManager.SetTwoFactorEnabledAsync(_user, enabled: true);
        var userId = await _userManager.GetUserIdAsync(_user);
        LogAuthenticatorEnabled(_logger, userId);

        _message = "Your authenticator app has been verified.";

        if (await _userManager.CountRecoveryCodesAsync(_user) is 0)
        {
            _recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(_user, 10);
        }
        else
        {
            IdentityStatusMessage = _message;
            _redirectManager.RedirectTo("Account/Manage/TwoFactorAuthentication");
        }
    }

    private async ValueTask LoadSharedKeyAndQrCodeUriAsync(ApplicationUser user)
    {
        // Load the authenticator key & QR code URI to display on the form
        var unformattedKey = await _userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(unformattedKey))
        {
            await _userManager.ResetAuthenticatorKeyAsync(user);
            unformattedKey = await _userManager.GetAuthenticatorKeyAsync(user);
        }

        if (unformattedKey is null)
        {
            throw new InvalidOperationException("The authenticator key could not be created.");
        }

        _sharedKey = FormatKey(unformattedKey);

        var email = await _userManager.GetEmailAsync(user) ??
            throw new InvalidOperationException("The user email address could not be loaded.");
        _authenticatorUri = GenerateQrCodeUri(email, unformattedKey);
    }

    [SuppressMessage("Globalization", "CA1308:Normalize strings to uppercase", Justification = "Authenticator keys are conventionally displayed in lowercase.")]
    private static string FormatKey(string unformattedKey)
    {
        var result = new StringBuilder();
        int currentPosition = 0;
        while (currentPosition + 4 < unformattedKey.Length)
        {
            result.Append(unformattedKey.AsSpan(currentPosition, 4)).Append(' ');
            currentPosition += 4;
        }
        if (currentPosition < unformattedKey.Length)
        {
            result.Append(unformattedKey.AsSpan(currentPosition));
        }

        return result.ToString().ToLowerInvariant();
    }

    private string GenerateQrCodeUri(string email, string unformattedKey)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            _authenticatorUriFormat,
            _urlEncoder.Encode("Microsoft.AspNetCore.Identity.UI"),
            _urlEncoder.Encode(email),
            unformattedKey);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User with ID '{UserId}' has enabled 2FA with an authenticator app.")]
    private static partial void LogAuthenticatorEnabled(ILogger logger, string userId);

    private sealed class InputModel
    {
        [Required]
        [StringLength(7, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
        [DataType(DataType.Text)]
        [Display(Name = "Verification Code")]
        public string Code { get; set; } = "";
    }
}
