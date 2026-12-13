using Microsoft.Playwright;
using Taduli.Testing;

namespace Taduli.EndToEndTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class WorkspaceViewTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task SmartViewsShowGroupedAndImportantTasks()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateAsync(page, "/planned", ".workspace-view-page");

        var today = page.Locator(".workspace-task-group")
            .Filter(new LocatorFilterOptions { HasText = "Today" });
        var tomorrow = page.Locator(".workspace-task-group")
            .Filter(new LocatorFilterOptions { HasText = "Tomorrow" });
        (await today.Locator(".task-row").CountAsync()).ShouldBe(4);
        (await tomorrow.Locator(".task-row").CountAsync()).ShouldBe(1);

        await page.Locator(".workspace-task-group")
            .GetByLabel("Open details for Send notes to the team")
            .ClickAsync();
        await page.Locator(".task-details-drawer .task-importance-button")
            .ClickAsync();
        await page.Locator(".task-details-close").ClickAsync();

        await page.GetByRole(
                AriaRole.Link,
                new PageGetByRoleOptions { Name = "Important", Exact = true })
            .First.ClickAsync();
        await page.WaitForURLAsync("**/important");
        await page.Locator(".workspace-view-page").WaitForAsync();

        await page.GetByLabel("Open details for Review homepage concepts")
            .WaitForAsync();
        await page.GetByLabel("Open details for Send notes to the team")
            .WaitForAsync();
    }

    [Fact]
    public async Task DesktopSearchOpensFilteredResultsAndCanClearNoResults()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateAsync(page, "/", ".my-day");
        var searchInput = page.Locator(".desktop-workspace-search input");
        await searchInput.FillAsync("homepage");
        await searchInput.PressAsync("Enter");

        await page.WaitForURLAsync("**/search?q=homepage");
        await page.Locator(".workspace-view-page").WaitForAsync();
        await page.GetByLabel("Open details for Review homepage concepts")
            .WaitForAsync();
        (await page.Locator(".task-row").CountAsync()).ShouldBe(1);

        await searchInput.FillAsync("passport");
        await searchInput.PressAsync("Enter");
        await page.WaitForURLAsync("**/search?q=passport");
        await page.GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions
                {
                    Name = "No results for “passport”",
                    Exact = true,
                })
            .WaitForAsync();

        await page.Locator(".search-empty-state fluent-button").ClickAsync();
        await page.WaitForURLAsync("**/search");
        await page.GetByText(
                "Find tasks by title.",
                new PageGetByTextOptions { Exact = true })
            .WaitForAsync();
    }

    [Fact]
    public async Task MobileShoppingQuickAddSavesToTheSelectedList()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);

        await NavigateAsync(page, "/lists/shopping", ".list-management-page");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Buy lemons");
        await input.PressAsync("Enter");

        await page.GetByText(
                "Added to Shopping.",
                new PageGetByTextOptions { Exact = true })
            .WaitForAsync();
        await page.Locator(".list-task-section .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Buy lemons Shopping" })
            .WaitForAsync();
    }

    [Fact]
    public async Task MobileSearchShowsNoResultsAndKeepsHeaderActionsVisible()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);

        await NavigateAsync(
            page,
            "/search?q=passport",
            ".workspace-view-page");

        var searchActionVisible = await page.Locator(".mobile-workspace-search")
            .IsVisibleAsync();
        var accountActionVisible = await page.Locator(".account-menu")
            .IsVisibleAsync();
        searchActionVisible.ShouldBeTrue();
        accountActionVisible.ShouldBeTrue();

        var actionsStayInsideViewport = await page.EvaluateAsync<bool>(
            "() => { const actions = [...document.querySelectorAll(" +
            "'.mobile-workspace-search, .account-menu')]; return actions.every(" +
            "element => element.getBoundingClientRect().right <= window.innerWidth); }");
        actionsStayInsideViewport.ShouldBeTrue();

        var navigationFitsViewport = await page.EvaluateAsync<bool>(
            "() => [...document.querySelectorAll('#mobile-menu .mobile-nav-link')]" +
            ".every(element => element.getBoundingClientRect().right <= window.innerWidth)");
        navigationFitsViewport.ShouldBeTrue();

        await page.GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions
                {
                    Name = "No results for “passport”",
                    Exact = true,
                })
            .WaitForAsync();
        var mobileSearch = page.Locator("#workspace-search-query input");
        await mobileSearch.WaitForAsync();
        await mobileSearch.FillAsync("homepage");
        await page.WaitForURLAsync("**/search?q=homepage");
        await page.GetByLabel("Open details for Review homepage concepts")
                .WaitForAsync();
    }

    private async Task<BrowserContextFixture> OpenBrowserAsync()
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
        return new BrowserContextFixture(playwright, browser, context);
    }

    private static async Task NavigateAsync(
        IPage page,
        string url,
        string interactiveSelector)
    {
        await page.GotoAsync(
            url,
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForFunctionAsync(
            "selector => { const root = document.querySelector(selector); " +
            "return root && [...root.querySelectorAll('*')].some(element => " +
            "element.getAttributeNames().some(name => name.startsWith('_bl_'))); }",
            interactiveSelector);
    }

    private sealed class BrowserContextFixture(
        IPlaywright playwright,
        IBrowser browser,
        IBrowserContext context) : IAsyncDisposable
    {
        public IBrowserContext Context => context;

        public async ValueTask DisposeAsync()
        {
            await context.DisposeAsync();
            await browser.DisposeAsync();
            playwright.Dispose();
        }
    }
}
