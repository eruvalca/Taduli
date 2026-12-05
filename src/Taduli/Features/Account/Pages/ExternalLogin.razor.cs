using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Features.Account.Pages;

public sealed partial class ExternalLogin(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IAccountProvisioningService accountProvisioningService,
    IdentityRedirectManager redirectManager,
    ILogger<ExternalLogin> logger)
{
    public const string LoginCallbackAction = "LoginCallback";

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? _message { get; set; }

    [SupplyParameterFromQuery]
    private string? RemoteError { get; set; }

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    [SupplyParameterFromQuery]
    private string? Action { get; set; }

    protected override async Task OnInitializedAsync()
    {
        if (RemoteError is not null)
        {
            RedirectWithError($"Error from Microsoft: {RemoteError}");
            return;
        }

        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null)
        {
            RedirectWithError("Error loading Microsoft login information.");
            return;
        }

        if (!HttpMethods.IsGet(HttpContext.Request.Method) ||
            !string.Equals(Action, LoginCallbackAction, StringComparison.Ordinal))
        {
            redirectManager.RedirectTo("Account/Login");
            return;
        }

        var result = await signInManager.ExternalLoginSignInAsync(
            info.LoginProvider,
            info.ProviderKey,
            isPersistent: false,
            bypassTwoFactor: true);

        if (result.Succeeded)
        {
            var linkedUser = await userManager.FindByLoginAsync(
                info.LoginProvider,
                info.ProviderKey);
            var provisioningResult = linkedUser is null
                ? new AccountProvisioningResult(
                    User: null,
                    ErrorMessage: "Microsoft authentication could not resolve the linked account.")
                : await accountProvisioningService.EnsureProvisionedAsync(
                    linkedUser,
                    HttpContext.RequestAborted);

            if (provisioningResult.User is null)
            {
                await signInManager.SignOutAsync();
                RedirectWithError(provisioningResult.ErrorMessage
                    ?? "The account could not be provisioned.");
                return;
            }

            LogExternalLogin(logger, info.Principal.Identity?.Name, info.LoginProvider);
            redirectManager.RedirectTo(ReturnUrl);
            return;
        }

        if (result.IsLockedOut)
        {
            redirectManager.RedirectTo("Account/Lockout");
            return;
        }

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
        {
            RedirectWithError("Microsoft did not provide an email address for this account.");
            return;
        }

        var firstLoginResult = await accountProvisioningService.ProvisionAsync(
            email,
            info,
            HttpContext.RequestAborted);
        if (firstLoginResult.User is null)
        {
            RedirectWithError(firstLoginResult.ErrorMessage
                ?? "The account could not be provisioned.");
            return;
        }

        LogUserCreated(logger, info.LoginProvider);
        await signInManager.SignInAsync(
            firstLoginResult.User,
            isPersistent: false,
            info.LoginProvider);
        redirectManager.RedirectTo(ReturnUrl);
    }

    private void RedirectWithError(string message)
    {
        _message = message;
        redirectManager.RedirectTo("Account/Login");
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
}
