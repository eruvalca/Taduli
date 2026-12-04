using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Taduli.Data;

namespace Taduli.Components.Account.Pages;

public sealed partial class ForgotPassword(
    UserManager<ApplicationUser> userManager,
    IEmailSender<ApplicationUser> emailSender,
    NavigationManager navigationManager,
    IdentityRedirectManager redirectManager)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IEmailSender<ApplicationUser> _emailSender = emailSender;
    private readonly NavigationManager _navigationManager = navigationManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    [SupplyParameterFromForm]
#pragma warning disable BL0008
    private InputModel Input { get; set; } = new();
#pragma warning restore BL0008

    private async Task OnValidSubmitAsync()
    {
        var user = await _userManager.FindByEmailAsync(Input.Email);
        if (user is null || !(await _userManager.IsEmailConfirmedAsync(user)))
        {
            // Don't reveal that the user does not exist or is not confirmed
            _redirectManager.RedirectTo("Account/ForgotPasswordConfirmation");
            return;
        }

        // For more information on how to enable account confirmation and password reset please
        // visit https://go.microsoft.com/fwlink/?LinkID=532713
        var code = await _userManager.GeneratePasswordResetTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var callbackUrl = _navigationManager.GetUriWithQueryParameters(
            _navigationManager.ToAbsoluteUri("Account/ResetPassword").AbsoluteUri,
            new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = code });

        await _emailSender.SendPasswordResetLinkAsync(user, Input.Email, HtmlEncoder.Default.Encode(callbackUrl));

        _redirectManager.RedirectTo("Account/ForgotPasswordConfirmation");
    }

    private sealed class InputModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";
    }
}
