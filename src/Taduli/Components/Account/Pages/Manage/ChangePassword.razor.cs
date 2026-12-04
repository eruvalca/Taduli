using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages.Manage;

public sealed partial class ChangePassword(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IdentityRedirectManager redirectManager,
    ILogger<ChangePassword> logger)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private readonly ILogger<ChangePassword> _logger = logger;
    private string? _message;
    private ApplicationUser? _user;
    private bool _hasPassword;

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

        _hasPassword = await _userManager.HasPasswordAsync(_user);
        if (!_hasPassword)
        {
            _redirectManager.RedirectTo("Account/Manage/SetPassword");
        }
    }

    private async Task OnValidSubmitAsync()
    {
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        var changePasswordResult = await _userManager.ChangePasswordAsync(_user, Input.OldPassword, Input.NewPassword);
        if (!changePasswordResult.Succeeded)
        {
            _message = $"Error: {string.Join(',', changePasswordResult.Errors.Select(static error => error.Description))}";
            return;
        }

        await _signInManager.RefreshSignInAsync(_user);
        LogPasswordChanged(_logger);

        IdentityStatusMessage = "Your password has been changed";
        _redirectManager.RedirectToCurrentPage();
    }

    private sealed class InputModel
    {
        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Current password")]
        public string OldPassword { get; set; } = "";

        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string NewPassword { get; set; } = "";

        [DataType(DataType.Password)]
        [Display(Name = "Confirm new password")]
        [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = "";
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User changed their password successfully.")]
    private static partial void LogPasswordChanged(ILogger logger);
}
