using System.Diagnostics;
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
            RedirectWithError(
                "Your sign-in session ended. Please sign in again.",
                "retry");
            return;
        }

        var displayName = info.Principal.Identity?.Name;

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
                ? new AccountProvisioningFailed(
                    "Microsoft authentication could not resolve the linked account.")
                : await accountProvisioningService.EnsureProvisionedAsync(
                    linkedUser,
                    displayName,
                    HttpContext.RequestAborted);

            switch (provisioningResult)
            {
                case AccountProvisioningFailed failed:
                    await signInManager.SignOutAsync();
                    RedirectWithError(failed.ErrorMessage);
                    return;
                case AccountProvisioningSucceeded succeeded:
                    await signInManager.SignInAsync(
                        succeeded.User,
                        isPersistent: false,
                        info.LoginProvider);
                    LogExternalLogin(logger, info.Principal.Identity?.Name, info.LoginProvider);
                    redirectManager.RedirectTo(ReturnUrl);
                    return;
                case null:
                    throw new UnreachableException(
                        "Account provisioning returned an empty union.");
            }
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
            displayName,
            info,
            HttpContext.RequestAborted);
        switch (firstLoginResult)
        {
            case AccountProvisioningFailed failed:
                RedirectWithError(failed.ErrorMessage);
                return;
            case AccountProvisioningSucceeded succeeded:
                LogUserCreated(logger, info.LoginProvider);
                await signInManager.SignInAsync(
                    succeeded.User,
                    isPersistent: false,
                    info.LoginProvider);
                redirectManager.RedirectTo(ReturnUrl);
                return;
            case null:
                throw new UnreachableException(
                    "Account provisioning returned an empty union.");
        }
    }

    private void RedirectWithError(string message, string? state = null)
    {
        _message = message;
        var queryParameters = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["ReturnUrl"] = ReturnUrl,
        };
        if (state is not null)
        {
            queryParameters["state"] = state;
        }

        redirectManager.RedirectTo("Account/Login", queryParameters);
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
