using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages.Manage;

public sealed partial class DeletePersonalData(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IdentityRedirectManager redirectManager,
    ILogger<DeletePersonalData> logger)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private readonly ILogger<DeletePersonalData> _logger = logger;
    private string? _message;
    private ApplicationUser? _user;
    private bool _requirePassword;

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
        _requirePassword = await _userManager.HasPasswordAsync(_user);
    }

    private async Task OnValidSubmitAsync()
    {
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        if (_requirePassword && !await _userManager.CheckPasswordAsync(_user, Input.Password))
        {
            _message = "Error: Incorrect password.";
            return;
        }

        var result = await _userManager.DeleteAsync(_user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Unexpected error occurred deleting user.");
        }

        await _signInManager.SignOutAsync();

        var userId = await _userManager.GetUserIdAsync(_user);
        LogUserDeleted(_logger, userId);

        _redirectManager.RedirectToCurrentPage();
    }

    private sealed class InputModel
    {
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User with ID '{UserId}' deleted themselves.")]
    private static partial void LogUserDeleted(ILogger logger, string userId);
}
