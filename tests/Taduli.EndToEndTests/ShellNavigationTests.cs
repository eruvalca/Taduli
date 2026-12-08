using Microsoft.Playwright;
using Taduli.Testing;

namespace Taduli.EndToEndTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class ShellNavigationTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task DesktopNavigationExposesTaduliDestinationsAndNoDemoPages()
    {
        using var discoveryClient = fixture.CreateHttpClient();
        var baseUri = discoveryClient.BaseAddress.ShouldNotBeNull();

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync(
            new BrowserNewContextOptions
            {
                BaseURL = baseUri.AbsoluteUri,
                IgnoreHTTPSErrors = true,
                ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
            });
        var page = await context.NewPageAsync();

        await page.GotoAsync("/");

        var myDayVisible = await page.GetByText(
            "My Day",
            new PageGetByTextOptions { Exact = true }).First.IsVisibleAsync();
        myDayVisible.ShouldBeTrue();
        var importantVisible = await page.GetByText(
            "Important",
            new PageGetByTextOptions { Exact = true }).First.IsVisibleAsync();
        importantVisible.ShouldBeTrue();
        var plannedVisible = await page.GetByText(
            "Planned",
            new PageGetByTextOptions { Exact = true }).First.IsVisibleAsync();
        plannedVisible.ShouldBeTrue();
        var allTasksVisible = await page.GetByText(
            "All tasks",
            new PageGetByTextOptions { Exact = true }).IsVisibleAsync();
        allTasksVisible.ShouldBeTrue();

        var content = await page.ContentAsync();
        content.ShouldNotContain(">Counter<");
        content.ShouldNotContain(">Weather<");
        content.ShouldNotContain(">Data demo<");
    }

    [Fact]
    public async Task MobileNavigationExposesBottomDestinationLinks()
    {
        using var discoveryClient = fixture.CreateHttpClient();
        var baseUri = discoveryClient.BaseAddress.ShouldNotBeNull();

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync(
            new BrowserNewContextOptions
            {
                BaseURL = baseUri.AbsoluteUri,
                IgnoreHTTPSErrors = true,
                ViewportSize = new ViewportSize { Width = 390, Height = 844 },
            });
        var page = await context.NewPageAsync();

        await page.GotoAsync("/");

        var mobileNav = page.Locator(".mobile-nav");
        var mobileNavVisible = await mobileNav.IsVisibleAsync();
        mobileNavVisible.ShouldBeTrue();
        var mobileMyDayVisible = await mobileNav.GetByText(
            "My Day",
            new LocatorGetByTextOptions { Exact = true }).IsVisibleAsync();
        mobileMyDayVisible.ShouldBeTrue();
        var mobileListsVisible = await mobileNav.GetByText(
            "Lists",
            new LocatorGetByTextOptions { Exact = true }).IsVisibleAsync();
        mobileListsVisible.ShouldBeTrue();

        await mobileNav.GetByText(
            "Lists",
            new LocatorGetByTextOptions { Exact = true }).ClickAsync();
        await page.WaitForURLAsync("**/lists");
        var workLink = page.Locator(".mobile-list-picker")
            .GetByText("Work", new LocatorGetByTextOptions { Exact = true });
        await workLink.WaitForAsync();
        var workLinkVisible = await workLink.IsVisibleAsync();
        workLinkVisible.ShouldBeTrue();

        var signInLink = page.Locator("#account-menu-trigger");
        var signInHref = await signInLink.GetAttributeAsync("href");
        signInHref.ShouldNotBeNull();
        signInHref.ShouldContain("/Account/Login");
    }

    [Fact]
    public async Task TabletNavigationKeepsSidebarAvailable()
    {
        using var discoveryClient = fixture.CreateHttpClient();
        var baseUri = discoveryClient.BaseAddress.ShouldNotBeNull();

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync(
            new BrowserNewContextOptions
            {
                BaseURL = baseUri.AbsoluteUri,
                IgnoreHTTPSErrors = true,
                ViewportSize = new ViewportSize { Width = 700, Height = 900 },
            });
        var page = await context.NewPageAsync();

        await page.GotoAsync("/");

        var sidebar = page.Locator("#main-menu");
        var sidebarVisible = await sidebar.IsVisibleAsync();
        sidebarVisible.ShouldBeTrue();
        var mobileNavVisible = await page.Locator(".mobile-nav").IsVisibleAsync();
        mobileNavVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task DesktopNavigationRoutesToWorkspaceDestinations()
    {
        using var discoveryClient = fixture.CreateHttpClient();
        var baseUri = discoveryClient.BaseAddress.ShouldNotBeNull();

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync(
            new BrowserNewContextOptions
            {
                BaseURL = baseUri.AbsoluteUri,
                IgnoreHTTPSErrors = true,
                ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
            });
        var page = await context.NewPageAsync();

        await page.GotoAsync("/");

        foreach (var destination in new[]
                 {
                     (LinkName: "Important", Href: "/important", Heading: "Important"),
                     (LinkName: "Planned", Href: "/planned", Heading: "Planned"),
                     (LinkName: "All tasks", Href: "/lists", Heading: "Lists"),
                 })
        {
            await page.GetByRole(
                AriaRole.Link,
                new PageGetByRoleOptions { Name = destination.LinkName, Exact = true })
                .First.ClickAsync();
            await page.WaitForURLAsync($"**{destination.Href}");
            await page.Locator("h1")
                .Filter(new LocatorFilterOptions { HasText = destination.Heading })
                .WaitForAsync();
            var headingVisible = await page.GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions { Name = destination.Heading, Exact = true })
                .IsVisibleAsync();
            headingVisible.ShouldBeTrue();
        }
    }
}
