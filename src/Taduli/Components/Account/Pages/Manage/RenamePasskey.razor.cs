using System.Buffers.Text;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages.Manage;

public sealed partial class RenamePasskey(
    UserManager<ApplicationUser> userManager,
    IdentityRedirectManager redirectManager)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private ApplicationUser? _user;
    private UserPasskeyInfo? _passkey;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    [Parameter]
    public string? Id { get; set; }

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
        _ = IdentityStatusMessage;
        IdentityStatusMessage = null;

        _user = await _userManager.GetUserAsync(HttpContext.User);
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        byte[] credentialId;
        try
        {
            credentialId = Base64Url.DecodeFromChars(Id);
        }
        catch (FormatException)
        {
            IdentityStatusMessage = "Error: The specified passkey ID had an invalid format.";
            _redirectManager.RedirectTo("Account/Manage/Passkeys");
            return;
        }

        _passkey = await _userManager.GetPasskeyAsync(_user, credentialId);
        if (_passkey is null)
        {
            IdentityStatusMessage = "Error: The specified passkey could not be found.";
            _redirectManager.RedirectTo("Account/Manage/Passkeys");
            return;
        }
    }

    private async Task RenameAsync()
    {
        if (_user is null || _passkey is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        _passkey.Name = Input.Name;
        var result = await _userManager.AddOrUpdatePasskeyAsync(_user, _passkey);
        if (!result.Succeeded)
        {
            IdentityStatusMessage = "Error: The passkey could not be updated.";
            _redirectManager.RedirectTo("Account/Manage/Passkeys");
            return;
        }

        IdentityStatusMessage = "Passkey updated successfully.";
        _redirectManager.RedirectTo("Account/Manage/Passkeys");
    }

    private sealed class InputModel
    {
        [Required]
        [StringLength(200, ErrorMessage = "Passkey names must be no longer than {1} characters.")]
        public string Name { get; set; } = "";
    }
}
