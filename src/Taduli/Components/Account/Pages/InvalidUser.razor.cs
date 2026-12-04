using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Components.Account.Pages;

public sealed partial class InvalidUser(
    UserManager<ApplicationUser> userManager)
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private string? _message;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = new DefaultHttpContext();

    protected override void OnInitialized()
    {
        _message = $"Error: Unable to load user with ID '{_userManager.GetUserId(HttpContext.User)}'.";
    }
}
