using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages.Manage;

public sealed partial class PersonalData(
    UserManager<ApplicationUser> userManager,
    IdentityRedirectManager redirectManager)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IdentityRedirectManager _redirectManager = redirectManager;
    private string? _message;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        _message = IdentityStatusMessage;
        IdentityStatusMessage = null;

        var user = await _userManager.GetUserAsync(HttpContext.User);
        if (user is null)
        {
            _redirectManager.RedirectTo("Account/InvalidUser");
        }
    }
}
