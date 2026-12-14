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
    public async Task AccountNavigationPreservesVisibleNameInAccessibleLabel()
    {
        var email = $"nav-{Guid.NewGuid():N}@example.test";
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

        var signInResponse = await context.APIRequest.PostAsync(
            $"{AspireTestHostFixture.SignInPath}?email={Uri.EscapeDataString(email)}",
            new APIRequestContextOptions
            {
                Headers = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [AspireTestHostFixture.SignInTokenHeaderName] = fixture.SignInToken,
                },
            });
        signInResponse.Status.ShouldBe(204);

        await page.GotoAsync("/");

        var accessibleName = $"{email}: Account management";
        var accountLink = page.Locator("#main-menu").GetByRole(
            AriaRole.Link,
            new LocatorGetByRoleOptions { Name = accessibleName, Exact = true });
        var accountLinkVisible = await accountLink.IsVisibleAsync();
        accountLinkVisible.ShouldBeTrue();
        var accountText = await accountLink.InnerTextAsync();
        accountText.ShouldBe(email);

        await page.SetViewportSizeAsync(820, 960);

        var tabletAccountLink = page.Locator("#main-menu").GetByRole(
            AriaRole.Link,
            new LocatorGetByRoleOptions { Name = accessibleName, Exact = true });
        var tabletAccountTitle = await tabletAccountLink.GetAttributeAsync("title");
        tabletAccountTitle.ShouldBe("Account management");
        var tabletAccountLabelVisible = await tabletAccountLink
            .Locator(".nav-label-text")
            .IsVisibleAsync();
        tabletAccountLabelVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task TabletNavigationUsesIconRail()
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
                ViewportSize = new ViewportSize { Width = 820, Height = 960 },
            });
        var page = await context.NewPageAsync();

        foreach (var path in new[] { "/", "/?state=fresh" })
        {
            await page.GotoAsync(path);

            var sidebar = page.Locator("#main-menu");
            await sidebar.WaitForAsync();
            await page.WaitForFunctionAsync(
                "() => { const sidebar = document.querySelector('#main-menu'); " +
                "return !document.querySelector('blazor-ssr') && sidebar && " +
                "sidebar.getBoundingClientRect().width > 0 && " +
                "[...sidebar.querySelectorAll('*')].some(element => " +
                "element.getAttributeNames().some(name => name.startsWith('_bl_'))); }");
            var sidebarBox = await sidebar.BoundingBoxAsync();
            sidebarBox.ShouldNotBeNull();
            sidebarBox.Width.ShouldBeInRange(59.5f, 60.5f);

            var contentBox = await page.Locator(".main").BoundingBoxAsync();
            contentBox.ShouldNotBeNull();
            contentBox.X.ShouldBeInRange(59.5f, 60.5f);
            contentBox.Width.ShouldBeInRange(759.5f, 760.5f);

            var myDayLink = sidebar.GetByRole(
                AriaRole.Link,
                new LocatorGetByRoleOptions { Name = "My Day", Exact = true });
            var myDayLinkVisible = await myDayLink.IsVisibleAsync();
            myDayLinkVisible.ShouldBeTrue();
            var myDayTitle = await myDayLink.GetAttributeAsync("title");
            myDayTitle.ShouldBe("My Day");
            var workLink = sidebar.GetByRole(
                AriaRole.Link,
                new LocatorGetByRoleOptions { Name = "Work", Exact = true });
            var workLinkVisible = await workLink.IsVisibleAsync();
            workLinkVisible.ShouldBeTrue();
            var workTitle = await workLink.GetAttributeAsync("title");
            workTitle.ShouldBe("Work");

            var myDayLabelVisible = await myDayLink.Locator(".nav-label-text")
                .IsVisibleAsync();
            myDayLabelVisible.ShouldBeFalse();
            var workLabelVisible = await workLink.Locator(".nav-label-text")
                .IsVisibleAsync();
            workLabelVisible.ShouldBeFalse();

            var newListButtonBox = await sidebar.Locator(".new-list-nav-button")
                .BoundingBoxAsync();
            newListButtonBox.ShouldNotBeNull();
            newListButtonBox.Width.ShouldBeInRange(39.5f, 40.5f);

            var mobileNavVisible = await page.Locator(".mobile-nav").IsVisibleAsync();
            mobileNavVisible.ShouldBeFalse();
        }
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
