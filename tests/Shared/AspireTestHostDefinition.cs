using System.Diagnostics.CodeAnalysis;

namespace Taduli.Testing;

[SuppressMessage(
    "Maintainability",
    "CA1515:Consider making public types internal",
    Justification = "xUnit collection fixtures require a public collection definition.")]
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class AspireTestHostDefinition
    : ICollectionFixture<AspireTestHostFixture>
{
    public const string Name = "Aspire test host";
}
