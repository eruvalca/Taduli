using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Taduli.Data;

namespace Taduli.Components.Account.Pages;

public sealed partial class ExternalLogin(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IUserStore<ApplicationUser> userStore,
    IEmailSender<ApplicationUser> emailSender,
    NavigationManager navigationManager,
    IdentityRedirectManager redirectManager,
    ILogger<ExternalLogin> logger)
{
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IUserStore<ApplicationUser> _userStore = userStore;
    private readonly IEmailSender<ApplicationUser> _emailSender = emailSender;
    private readonly NavigationManager _navigationManager = navigationManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private readonly ILogger<ExternalLogin> _logger = logger;
    public const string LoginCallbackAction = "LoginCallback";

    private string? _message;
    private ExternalLoginInfo? _externalLoginInfo;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    [SupplyParameterFromForm]
#pragma warning disable BL0008
    private InputModel Input { get; set; } = new();
#pragma warning restore BL0008

    [SupplyParameterFromQuery]
    private string? RemoteError { get; set; }

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    [SupplyParameterFromQuery]
    private string? Action { get; set; }

    private string? ProviderDisplayName => _externalLoginInfo?.ProviderDisplayName;

    protected override async Task OnInitializedAsync()
    {
        _message = IdentityStatusMessage;
        IdentityStatusMessage = null;
        if (RemoteError is not null)
        {
            IdentityStatusMessage = $"Error from external provider: {RemoteError}";
            _redirectManager.RedirectTo("Account/Login");
            return;
        }

        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info is null)
        {
            IdentityStatusMessage = "Error loading external login information.";
            _redirectManager.RedirectTo("Account/Login");
            return;
        }

        _externalLoginInfo = info;

        if (HttpMethods.IsGet(HttpContext.Request.Method))
        {
            if (string.Equals(Action, LoginCallbackAction, StringComparison.Ordinal))
            {
                await OnLoginCallbackAsync();
                return;
            }

            // We should only reach this page via the login callback, so redirect back to
            // the login page if we get here some other way.
            _redirectManager.RedirectTo("Account/Login");
        }
    }

    private async Task OnLoginCallbackAsync()
    {
        if (_externalLoginInfo is null)
        {
            IdentityStatusMessage = "Error loading external login information.";
            _redirectManager.RedirectTo("Account/Login");
            return;
        }

        // Sign in the user with this external login provider if the user already has a login.
        var result = await _signInManager.ExternalLoginSignInAsync(
            _externalLoginInfo.LoginProvider,
            _externalLoginInfo.ProviderKey,
            isPersistent: false,
            bypassTwoFactor: true);

        if (result.Succeeded)
        {
            LogExternalLogin(
                _logger,
                _externalLoginInfo.Principal.Identity?.Name,
                _externalLoginInfo.LoginProvider);
            _redirectManager.RedirectTo(ReturnUrl);
            return;
        }
        if (result.IsLockedOut)
        {
            _redirectManager.RedirectTo("Account/Lockout");
            return;
        }

        // If the user does not have an account, then ask the user to create an account.
        if (_externalLoginInfo.Principal.HasClaim(static claim => string.Equals(
            claim.Type,
            ClaimTypes.Email,
            StringComparison.Ordinal)))
        {
            Input.Email = _externalLoginInfo.Principal.FindFirstValue(ClaimTypes.Email) ?? "";
        }
    }

    private async Task OnValidSubmitAsync()
    {
        if (_externalLoginInfo is null)
        {
            IdentityStatusMessage = "Error loading external login information during confirmation.";
            _redirectManager.RedirectTo("Account/Login");
            return;
        }

        var emailStore = GetEmailStore();
        var user = CreateUser();

        await _userStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);
        await emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);

        var result = await _userManager.CreateAsync(user);
        if (result.Succeeded)
        {
            result = await _userManager.AddLoginAsync(user, _externalLoginInfo);
            if (result.Succeeded)
            {
                LogUserCreated(_logger, _externalLoginInfo.LoginProvider);

                var userId = await _userManager.GetUserIdAsync(user);
                var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

                var callbackUrl = _navigationManager.GetUriWithQueryParameters(
                    _navigationManager.ToAbsoluteUri("Account/ConfirmEmail").AbsoluteUri,
                    new Dictionary<string, object?>(StringComparer.Ordinal) { ["userId"] = userId, ["code"] = code });
                await _emailSender.SendConfirmationLinkAsync(user, Input.Email, HtmlEncoder.Default.Encode(callbackUrl));

                // If confirmation is required, we need to show the link if we don't have a real email sender
                if (!await _signInManager.CanSignInAsync(user))
                {
                    _redirectManager.RedirectTo("Account/RegisterConfirmation", new Dictionary<string, object?>(StringComparer.Ordinal) { ["email"] = Input.Email });
                }
                else
                {
                    await _signInManager.SignInAsync(user, isPersistent: false, _externalLoginInfo.LoginProvider);
                    _redirectManager.RedirectTo(ReturnUrl);
                }
            }
        }
        else
        {
            _message = $"Error: {string.Join(',', result.Errors.Select(static error => error.Description))}";
        }
    }

    private ApplicationUser CreateUser()
    {
        try
        {
            return Activator.CreateInstance<ApplicationUser>();
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException($"Can't create an instance of '{nameof(ApplicationUser)}'. " +
                $"Ensure that '{nameof(ApplicationUser)}' is not an abstract class and has a parameterless constructor",
                exception);
        }
    }

    private IUserEmailStore<ApplicationUser> GetEmailStore()
    {
        if (!_userManager.SupportsUserEmail)
        {
            throw new NotSupportedException("The default UI requires a user store with email support.");
        }
        return _userStore as IUserEmailStore<ApplicationUser> ?? throw new InvalidOperationException("The user store does not support email.");
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "{Name} logged in with {LoginProvider} provider.")]
    private static partial void LogExternalLogin(
        ILogger logger,
        string? name,
        string loginProvider);

    [LoggerMessage(Level = LogLevel.Information, Message = "User created an account using {Name} provider.")]
    private static partial void LogUserCreated(ILogger logger, string name);

    private sealed class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";
    }
}
