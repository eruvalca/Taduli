---
applyTo: "tests/**"
---

# Tests

- The test application uses Microsoft Testing Platform and xUnit v3, selected by `global.json` and `Taduli.UnitTests.csproj`.
- Use Shouldly assertions. `BannedSymbols.txt` bans `Xunit.Assert`.
- Pass `TestContext.Current.CancellationToken` to test operations that accept cancellation.
- Run the project with `dotnet test --project tests/Taduli.UnitTests/Taduli.UnitTests.csproj`.
- Select one test by passing an xUnit simple filter after `--`, for example `--filter-method Taduli.UnitTests.ServiceDefaultsTests.AddServiceDefaultsRegistersHealthyLivenessCheck`.
