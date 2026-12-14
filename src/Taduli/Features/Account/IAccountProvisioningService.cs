using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Identity;
using Taduli.Data;

namespace Taduli.Features.Account;

[SuppressMessage(
    "Maintainability",
    "CA1515:Consider making public types internal",
    Justification = "The interface is injected into a public Razor component constructor.")]
public interface IAccountProvisioningService
{
    Task<AccountProvisioningResult> ProvisionAsync(
        string email,
        string? displayName,
        ExternalLoginInfo? externalLogin,
        CancellationToken cancellationToken);

    Task<AccountProvisioningResult> EnsureProvisionedAsync(
        ApplicationUser user,
        string? displayName,
        CancellationToken cancellationToken);
}
