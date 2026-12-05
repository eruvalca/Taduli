using Microsoft.AspNetCore.Identity;

namespace Taduli.Data;

public sealed class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
}

