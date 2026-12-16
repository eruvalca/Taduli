---
applyTo: "tests/**"
---

# Tests

- The test application uses Microsoft Testing Platform and xUnit v3, selected by `global.json` and `Taduli.UnitTests.csproj`.
- Use Shouldly assertions.
- To assert account-provisioning outcomes, switch on `AccountProvisioningResult` and handle its success, failure, and empty cases.
- Pass `TestContext.Current.CancellationToken` to test operations that accept cancellation.
- Run the affected test project with `dotnet test --project <test-project-path>`.
- Select one test by passing an xUnit simple filter after `--`, for example `--filter-method Taduli.UnitTests.ServiceDefaultsTests.AddServiceDefaultsRegistersHealthyLivenessCheck`.
