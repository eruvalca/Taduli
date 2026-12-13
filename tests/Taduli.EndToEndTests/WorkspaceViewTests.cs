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

        await page.GetByLabel("Open details for Send revised scope")
            .ClickAsync();
        await page.Locator(".task-details-drawer").WaitForAsync();
        (await page.Locator(".task-status-label.is-my-day").CountAsync())
            .ShouldBe(0);
        await page.Locator(".task-details-close").ClickAsync();
        await page.Locator(".task-details-drawer").WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Detached,
            });

        await page.Locator(".workspace-task-group")
            .GetByLabel("Open details for Send notes to the team")
            .ClickAsync();
        await page.Locator(".task-details-drawer").WaitForAsync();
        await page.Locator(".task-details-drawer .task-importance-button")
            .ClickAsync();
        await page.Locator(".task-details-close").ClickAsync();
        await page.Locator(".task-details-drawer").WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Detached,
            });

        await page.GetByRole(
                AriaRole.Link,
                new PageGetByRoleOptions { Name = "Important", Exact = true })
            .First.ClickAsync();
        await page.WaitForURLAsync("**/important");
        await page.Locator(".workspace-view-page").WaitForAsync();
        await WaitForElementToBecomeInteractiveAsync(
            page,
            ".workspace-view-page");

        await page.GetByLabel("Open details for Review homepage concepts")
            .WaitForAsync();
        await page.GetByLabel("Open details for Review homepage concepts")
            .ClickAsync();
        await page.Locator(".task-details-drawer").WaitForAsync();
        await page.Locator(".task-status-label.is-my-day").WaitForAsync();

        var completedTask = page.Locator(".task-row")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await completedTask.Locator("fluent-checkbox").ClickAsync();
        await completedTask.WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Detached,
            });
        await page.WaitForFunctionAsync(
            "() => { const button = document.querySelector(" +
            "'.task-details-drawer .task-complete-button'); return " +
            "document.activeElement === button || " +
            "button?.shadowRoot?.activeElement != null; }");
        await page.Locator(".task-details-close").ClickAsync();
        await page.Locator(".task-details-drawer").WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Detached,
            });

        var starredWithoutDrawer = page.Locator(".task-row")
            .Filter(new LocatorFilterOptions { HasText = "Send notes to the team" });
        await starredWithoutDrawer.Locator(".importance-button").ClickAsync();
        await starredWithoutDrawer.WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Detached,
            });
        await page.WaitForFunctionAsync(
            "() => document.activeElement === " +
            "document.querySelector('#workspace-view-title-tasks')");
    }

    [Fact]
    public async Task DesktopSearchOpensFilteredResultsAndCanClearNoResults()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateAsync(page, "/lists/shopping", ".list-management-page");
        await page.Locator(".add-task").ClickAsync();
        await page.Locator("#quick-add-title input")
            .FillAsync("Desktop search keeps state");
        await page.Locator("#quick-add-title input").PressAsync("Enter");
        await page.GetByText(
                "Added to Shopping.",
                new PageGetByTextOptions { Exact = true })
            .WaitForAsync();

        var searchInput = page.Locator(".desktop-workspace-search input");
        await WaitForSearchToBecomeInteractiveAsync(page);
        await searchInput.FillAsync("Desktop search keeps state");
        var desktopSearchNavigation = page.WaitForURLAsync(
            "**/search?q=Desktop%20search%20keeps%20state");
        await searchInput.PressAsync("Enter");
        await desktopSearchNavigation;
        await page.Locator(".workspace-view-page").WaitForAsync();
        await page.GetByLabel("Open details for Desktop search keeps state")
            .WaitForAsync();
        (await page.Locator(".task-row").CountAsync()).ShouldBe(1);

        var searchResult = page.Locator(".task-row")
            .Filter(new LocatorFilterOptions
            {
                HasText = "Desktop search keeps state",
            });
        await searchResult.Locator(".task-open-button").ClickAsync();
        await page.Locator(".task-details-drawer").WaitForAsync();
        var completionCheckbox = searchResult.Locator("fluent-checkbox");
        await completionCheckbox.ClickAsync();
        await searchResult.Locator(".task-reopen-button").WaitForAsync();
        var checkboxRetainsFocus = await page.EvaluateAsync<bool>(
            "() => { const checkbox = document.querySelector(" +
            "'.task-row fluent-checkbox'); return document.activeElement === " +
            "checkbox || checkbox?.shadowRoot?.activeElement != null; }");
        checkboxRetainsFocus.ShouldBeTrue();

        await page.Locator(".task-details-close").ClickAsync();
        await page.Locator(".task-details-drawer").WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Detached,
            });

        await completionCheckbox.ClickAsync();
        await searchResult.Locator(".task-reopen-button").WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Detached,
            });
        checkboxRetainsFocus = await page.EvaluateAsync<bool>(
            "() => { const checkbox = document.querySelector(" +
            "'.task-row fluent-checkbox'); return document.activeElement === " +
            "checkbox || checkbox?.shadowRoot?.activeElement != null; }");
        checkboxRetainsFocus.ShouldBeTrue();

        await completionCheckbox.ClickAsync();
        await searchResult.Locator(".task-reopen-button").WaitForAsync();
        await searchResult.Locator(".task-reopen-button").ClickAsync();
        await page.WaitForFunctionAsync(
            "() => document.activeElement === " +
            "document.querySelector('#workspace-view-title-tasks')");

        await WaitForSearchToBecomeInteractiveAsync(page);
        await searchInput.FillAsync("passport");
        var noResultsNavigation = page.WaitForURLAsync("**/search?q=passport");
        await searchInput.PressAsync("Enter");
        await noResultsNavigation;
        await page.GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions
                {
                    Name = "No results for “passport”",
                    Exact = true,
                })
            .WaitForAsync();

        await WaitForElementToBecomeInteractiveAsync(
            page,
            ".search-empty-state fluent-button");
        var clearSearchNavigation = page.WaitForURLAsync("**/search");
        await page.Locator(".search-empty-state fluent-button").ClickAsync();
        await clearSearchNavigation;
        await page.GetByText(
                "Find tasks by title.",
                new PageGetByTextOptions { Exact = true })
            .WaitForAsync();
        await page.WaitForFunctionAsync(
            "() => document.querySelector(" +
            "'.desktop-workspace-search fluent-text-input')" +
            "?.shadowRoot?.activeElement?.tagName === 'INPUT'");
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
        await WaitForElementToBecomeInteractiveAsync(
            page,
            "#workspace-search-query");
        await WaitForElementToBecomeInteractiveAsync(
            page,
            ".search-empty-state fluent-button");
        var clearSearchNavigation = page.WaitForURLAsync("**/search");
        await page.Locator(".search-empty-state fluent-button").ClickAsync();
        await clearSearchNavigation;
        await page.WaitForFunctionAsync(
            "() => document.querySelector('#workspace-search-query')" +
            "?.shadowRoot?.activeElement?.tagName === 'INPUT'");
        await mobileSearch.FillAsync("homepage");
        var mobileSearchNavigation = page.WaitForURLAsync("**/search?q=homepage");
        await mobileSearch.PressAsync("Enter");
        await mobileSearchNavigation;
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
            "return !document.querySelector('blazor-ssr') && root && " +
            "[...root.querySelectorAll('*')].some(element => " +
            "element.getAttributeNames().some(name => name.startsWith('_bl_'))); }",
            interactiveSelector);
    }

    private static Task<IJSHandle> WaitForSearchToBecomeInteractiveAsync(
        IPage page) =>
        WaitForElementToBecomeInteractiveAsync(
            page,
            ".desktop-workspace-search-form");

    private static Task<IJSHandle> WaitForElementToBecomeInteractiveAsync(
        IPage page,
        string selector) =>
        page.WaitForFunctionAsync(
            "selector => { const root = document.querySelector(selector); " +
            "return !document.querySelector('blazor-ssr') && root && " +
            "(!root.localName.includes('-') || customElements.get(root.localName)) && " +
            "(root.getAttributeNames().some(name => " +
            "name.startsWith('_bl_')) || [...root.querySelectorAll('*')].some(" +
            "element => element.getAttributeNames().some(name => " +
            "name.startsWith('_bl_')))); }",
            selector);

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
