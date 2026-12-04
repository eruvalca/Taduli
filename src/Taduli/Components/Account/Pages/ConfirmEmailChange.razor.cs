using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Taduli.Data;

namespace Taduli.Components.Account.Pages;

public sealed partial class ConfirmEmailChange(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IdentityRedirectManager redirectManager)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private string? _message;

#pragma warning disable IDE0051
    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();
#pragma warning restore IDE0051

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    [SupplyParameterFromQuery]
    private string? UserId { get; set; }

    [SupplyParameterFromQuery]
    private string? Email { get; set; }

    [SupplyParameterFromQuery]
    private string? Code { get; set; }

    protected override async Task OnInitializedAsync()
    {
        _message = IdentityStatusMessage;
        IdentityStatusMessage = null;

        if (UserId is null || Email is null || Code is null)
        {
            IdentityStatusMessage = "Error: Invalid email change confirmation link.";
            _redirectManager.RedirectTo("Account/Login");
            return;
        }

        var user = await _userManager.FindByIdAsync(UserId);
        if (user is null)
        {
            _message = $"Error: Unable to find user with Id '{UserId}'";
            return;
        }

        var code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Code));
        var result = await _userManager.ChangeEmailAsync(user, Email, code);
        if (!result.Succeeded)
        {
            _message = "Error changing email.";
            return;
        }

        // In our UI email and user name are one and the same, so when we update the email
        // we need to update the user name.
        var setUserNameResult = await _userManager.SetUserNameAsync(user, Email);
        if (!setUserNameResult.Succeeded)
        {
            _message = "Error changing user name.";
            return;
        }

        await _signInManager.RefreshSignInAsync(user);
        _message = "Thank you for confirming your email change.";
    }
}
