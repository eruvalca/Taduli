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
- To interact with Auto-rendered UI in E2E tests, wait for target `_bl_` attributes after navigation; for Fluent navigation actions, also wait for streaming completion and custom-element registration, then start the URL wait before click or Enter.
- To test My Day actions, scope `fluent-checkbox` and `fluent-button` locators to the matching task row, suggestion row, plan card, or feedback region.
- To fill My Day quick-add in Playwright, use `page.Locator("#quick-add-title input")` to select the native textbox.
- To wait for rename/delete list dialogs in E2E tests, use visible `.list-dialog-primary-action` for rename and `.list-delete-button` for delete.
- To assert Taduli Fluent button hover or pressed colors in browser tests, wait for the expected computed background after the interaction before reading it.
