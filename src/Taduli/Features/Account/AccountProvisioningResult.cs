using System.Diagnostics.CodeAnalysis;

namespace Taduli.Features.Account;

[SuppressMessage(
    "Maintainability",
    "CA1515:Consider making public types internal",
    Justification = "The union crosses the public Razor component constructor boundary.")]
[SuppressMessage(
    "Performance",
    "CA1815:Override equals and operator equals on value types",
    Justification = "The C# 15 compiler generates equality for the union representation.")]
public readonly union AccountProvisioningResult(
    AccountProvisioningSucceeded,
    AccountProvisioningFailed);
