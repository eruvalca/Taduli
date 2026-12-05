using System.Diagnostics.CodeAnalysis;
using Taduli.Data;

namespace Taduli.Features.Account;

[SuppressMessage(
    "Maintainability",
    "CA1515:Consider making public types internal",
    Justification = "The result crosses the public Razor component constructor boundary.")]
public sealed record class AccountProvisioningResult(
    ApplicationUser? User,
    string? ErrorMessage);
