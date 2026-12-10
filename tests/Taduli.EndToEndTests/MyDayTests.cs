using Microsoft.Playwright;
using Taduli.Testing;

namespace Taduli.EndToEndTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class MyDayTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task PopulatedPlanCompletesTaskAndExposesCompletedList()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await page.GotoAsync("/");
        var openTask = page.Locator(".task-row")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await openTask.Locator("fluent-checkbox").ClickAsync();

        await page.GetByText("3 of 6 complete", new PageGetByTextOptions { Exact = true })
            .WaitForAsync();
        await page.Locator(".completed-toggle").ClickAsync();

        var completedTask = page.Locator(".task-row.is-completed")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await completedTask.WaitForAsync();
        (await completedTask.IsVisibleAsync()).ShouldBeTrue();
    }

    [Fact]
    public async Task FreshPlanCanAddAndUndoSuggestion()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await page.GotoAsync("/?state=fresh");
        var suggestion = page.Locator(".suggestion-row")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await suggestion.Locator("fluent-button").ClickAsync();

        await page.GetByText(
            "1 task planned",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        await page.Locator(".suggestion-feedback fluent-button").ClickAsync();

        await page.GetByText(
            "Nothing planned yet.",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        (await suggestion.IsVisibleAsync()).ShouldBeTrue();
    }

    [Fact]
    public async Task NoSuggestionsStateProvidesAUsefulEmptyMessage()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await page.GotoAsync("/?state=no-suggestions");

        var message = page.GetByText(
            "No suggestions today",
            new PageGetByTextOptions { Exact = true });
        await message.WaitForAsync();
        (await message.IsVisibleAsync()).ShouldBeTrue();
        (await page.Locator(".suggestion-row fluent-button").CountAsync()).ShouldBe(0);
    }

    private async Task<BrowserSession> OpenBrowserAsync()
    {
        using var discoveryClient = fixture.CreateHttpClient();
        var baseUri = discoveryClient.BaseAddress.ShouldNotBeNull();
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });
        var context = await browser.NewContextAsync(
            new BrowserNewContextOptions
            {
                BaseURL = baseUri.AbsoluteUri,
                IgnoreHTTPSErrors = true,
                ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
            });

        return new BrowserSession(playwright, browser, context);
    }

    private sealed class BrowserSession(
        IPlaywright playwright,
        IBrowser browser,
        IBrowserContext context) : IAsyncDisposable
    {
        public IBrowserContext Context { get; } = context;

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await browser.DisposeAsync();
            playwright.Dispose();
        }
    }
}
