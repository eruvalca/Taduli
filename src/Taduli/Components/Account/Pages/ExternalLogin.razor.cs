using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages;

public sealed partial class ExternalLogin(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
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

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            RedirectWithError("This email is already associated with another account. Sign in with its original provider.");
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
        };

        var createResult = await userManager.CreateAsync(user);
        if (!createResult.Succeeded)
        {
            RedirectWithError($"Error creating the account: {string.Join(", ", createResult.Errors.Select(static error => error.Description))}");
            return;
        }

        var addLoginResult = await userManager.AddLoginAsync(user, info);
        if (!addLoginResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            RedirectWithError("Microsoft authentication could not be linked to the new account.");
            return;
        }

        LogUserCreated(logger, info.LoginProvider);
        await signInManager.SignInAsync(user, isPersistent: false, info.LoginProvider);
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
