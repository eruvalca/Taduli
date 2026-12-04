using System.Buffers.Text;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages.Manage;

public sealed partial class Passkeys(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IdentityRedirectManager redirectManager)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private const int MaxPasskeyCount = 100;

    private string? _message;
    private ApplicationUser? _user;
    private IList<UserPasskeyInfo>? _currentPasskeys;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    [SupplyParameterFromForm]
    private string? Action { get; set; }

    [SupplyParameterFromForm]
    private string? CredentialId { get; set; }

#pragma warning disable IDE0032 // The backing field is required to recover from framework-supplied null form state.
    private PasskeyInputModel? _input;
#pragma warning restore IDE0032

    [SupplyParameterFromForm(FormName = "add-passkey")]
    private PasskeyInputModel Input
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
        _currentPasskeys = await _userManager.GetPasskeysAsync(_user);
    }

    private static string GetCredentialId(UserPasskeyInfo passkey) => Base64Url.EncodeToString(passkey.CredentialId);

    private async Task AddPasskeyAsync()
    {
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        if (!string.IsNullOrEmpty(Input.Error))
        {
            IdentityStatusMessage = $"Error: {Input.Error}";
            _redirectManager.RedirectToCurrentPage();
            return;
        }

        if (string.IsNullOrEmpty(Input.CredentialJson))
        {
            IdentityStatusMessage = "Error: The browser did not provide a passkey.";
            _redirectManager.RedirectToCurrentPage();
            return;
        }

        if (_currentPasskeys is { Count: >= MaxPasskeyCount })
        {
            IdentityStatusMessage = "Error: You have reached the maximum number of allowed passkeys.";
            _redirectManager.RedirectToCurrentPage();
            return;
        }

        var attestationResult = await _signInManager.PerformPasskeyAttestationAsync(Input.CredentialJson);
        if (!attestationResult.Succeeded)
        {
            IdentityStatusMessage = $"Error: Could not add the passkey: {attestationResult.Failure.Message}";
            _redirectManager.RedirectToCurrentPage();
            return;
        }

        // If the authenticator is known, assign the inferred name
        if (PasskeyAuthenticators.TryGetDefaultDisplayName(attestationResult.Passkey, out var defaultName))
        {
            attestationResult.Passkey.Name = defaultName;
        }

        var addPasskeyResult = await _userManager.AddOrUpdatePasskeyAsync(_user, attestationResult.Passkey);
        if (!addPasskeyResult.Succeeded)
        {
            IdentityStatusMessage = "Error: The passkey could not be added to your account.";
            _redirectManager.RedirectToCurrentPage();
            return;
        }

        // If a name was inferred, go back to the passkeys list
        if (!string.IsNullOrEmpty(attestationResult.Passkey.Name))
        {
            IdentityStatusMessage = "Your passkey was added successfully.";
            _redirectManager.RedirectToCurrentPage();
            return;
        }

        // For unknown authenticators, prompt the user to enter a name
        var credentialIdBase64Url = Base64Url.EncodeToString(attestationResult.Passkey.CredentialId);
        _redirectManager.RedirectTo($"Account/Manage/RenamePasskey/{credentialIdBase64Url}");
    }

    private async Task UpdatePasskeyAsync()
    {
        switch (Action)
        {
            case "rename":
                _redirectManager.RedirectTo($"Account/Manage/RenamePasskey/{CredentialId}");
                break;
            case "delete":
                await DeletePasskeyAsync();
                break;
            default:
                IdentityStatusMessage = $"Error: Unknown action '{Action}'.";
                _redirectManager.RedirectToCurrentPage();
                break;
        }
    }

    private async Task DeletePasskeyAsync()
    {
        if (_user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        byte[] credentialId;
        try
        {
            credentialId = Base64Url.DecodeFromChars(CredentialId ?? string.Empty);
        }
        catch (FormatException)
        {
            IdentityStatusMessage = "Error: The specified passkey ID had an invalid format.";
            _redirectManager.RedirectToCurrentPage();
            return;
        }

        var result = await _userManager.RemovePasskeyAsync(_user, credentialId);
        if (!result.Succeeded)
        {
            IdentityStatusMessage = "Error: The passkey could not be deleted.";
            _redirectManager.RedirectToCurrentPage();
            return;
        }

        IdentityStatusMessage = "Passkey deleted successfully.";
        _redirectManager.RedirectToCurrentPage();
    }
}
