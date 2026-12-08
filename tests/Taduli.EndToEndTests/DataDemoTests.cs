using Microsoft.Playwright;
using Taduli.Testing;

namespace Taduli.EndToEndTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class DataDemoTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task LoadsDataAfterInteractiveActivationWithoutUnhandledErrors()
    {
        using var discoveryClient = fixture.CreateHttpClient();
        var baseUri = discoveryClient.BaseAddress.ShouldNotBeNull();

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions
            {
                Headless = true,
            });
        await using var context = await browser.NewContextAsync(
            new BrowserNewContextOptions
            {
                BaseURL = baseUri.AbsoluteUri,
                IgnoreHTTPSErrors = true,
            });
        var page = await context.NewPageAsync();
        var pageErrors = new List<string>();
        page.PageError += (_, error) => pageErrors.Add(error);
        page.Console += (_, message) =>
        {
            if (string.Equals(message.Type, "error", StringComparison.Ordinal))
            {
                pageErrors.Add(message.Text);
            }
        };

        await page.GotoAsync("/");
        await page.GotoAsync("/data-demo");
        await page
            .GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions { Name = "Data fetching demo" })
            .WaitForAsync();
        await page.GetByText("Shared contract").WaitForAsync();
        await page.ReloadAsync();
        await page
            .GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions { Name = "Data fetching demo" })
            .WaitForAsync();
        await page.WaitForFunctionAsync(
            "() => [...document.querySelectorAll('p')].some(element => {"
            + "const text = element.textContent ?? '';"
            + "return text.includes('Active renderer:') && !text.includes('Active renderer: Static');"
            + "})",
            arg: null,
            new PageWaitForFunctionOptions
            {
                Timeout = 30_000,
            });

        pageErrors.ShouldNotContain(
            static error => error.Contains(
                "InvalidProgramException",
                StringComparison.Ordinal));
    }
}
