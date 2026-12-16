using Microsoft.Playwright;
using Taduli.Testing;

namespace Taduli.EndToEndTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class AccountMenuTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task ExplicitDarkThemeMatchesSystemDarkShellSurfaces()
    {
        await using var systemDarkBrowser = await OpenBrowserAsync(
            new ViewportSize { Width = 1440, Height = 900 },
            ColorScheme.Dark);
        await using var explicitDarkBrowser = await OpenBrowserAsync(
            new ViewportSize { Width = 1440, Height = 900 },
            ColorScheme.Light);
        var systemDarkPage = await systemDarkBrowser.Context.NewPageAsync();
        var explicitDarkPage = await explicitDarkBrowser.Context.NewPageAsync();

        await SignInAsync(
            systemDarkBrowser.Context,
            $"system-theme-{Guid.NewGuid():N}@example.test",
            "System Dark");
        await SignInAsync(
            explicitDarkBrowser.Context,
            $"explicit-theme-{Guid.NewGuid():N}@example.test",
            "Explicit Dark");
        await NavigateToMyDayAsync(systemDarkPage);
        await NavigateToMyDayAsync(explicitDarkPage);

        await explicitDarkPage.Locator("#account-menu-trigger").ClickAsync();
        var menu = explicitDarkPage.Locator("#account-menu-panel");
        await menu.WaitForAsync();
        await menu.Locator(".account-theme-choice")
            .Filter(new LocatorFilterOptions { HasText = "Dark" })
            .ClickAsync();
        await explicitDarkPage.WaitForFunctionAsync(
            "() => document.documentElement.dataset.taduliTheme === 'dark'");
        await explicitDarkPage.Keyboard.PressAsync("Escape");
        await menu.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
        });
        await explicitDarkPage.EvaluateAsync(
            "() => Promise.all(document.getAnimations().map(animation => " +
            "animation.finished.catch(() => undefined)))");

        foreach (var restoreOnStartup in new[] { false, true })
        {
            if (restoreOnStartup)
            {
                await explicitDarkPage.ReloadAsync();
                await WaitForAccountMenuToBecomeInteractiveAsync(explicitDarkPage);
                await explicitDarkPage.WaitForFunctionAsync(
                    "() => document.documentElement.dataset.taduliTheme === 'dark'");
            }

            foreach (var viewport in new[]
                     {
                         new ViewportSize { Width = 1440, Height = 900 },
                         new ViewportSize { Width = 820, Height = 960 },
                     })
            {
                await systemDarkPage.SetViewportSizeAsync(viewport.Width, viewport.Height);
                await explicitDarkPage.SetViewportSizeAsync(viewport.Width, viewport.Height);

                var expected = await ReadShellSurfaceStylesAsync(systemDarkPage);
                var actual = await ReadShellSurfaceStylesAsync(explicitDarkPage);
                foreach (var style in expected)
                {
                    actual[style.Key].ShouldBe(style.Value, $"Shell style '{style.Key}'");
                }
            }
        }
    }

    [Fact]
    public async Task DesktopAccountMenuShowsIdentityAndPersistsThemeSelection()
    {
        var email = $"account-menu-{Guid.NewGuid():N}@example.test";
        await using var browser = await OpenBrowserAsync(
            new ViewportSize { Width = 1440, Height = 900 },
            ColorScheme.Light);
        var page = await browser.Context.NewPageAsync();

        await SignInAsync(browser.Context, email, "Alex Morgan");
        await NavigateToMyDayAsync(page);

        var trigger = page.Locator("#account-menu-trigger");
        await trigger.ClickAsync();
        var menu = page.Locator("#account-menu-panel");
        await menu.WaitForAsync();
        (await menu.InnerTextAsync()).ShouldContain("Alex Morgan");
        (await menu.InnerTextAsync()).ShouldContain(email);
        (await menu.InnerTextAsync()).ShouldContain("Personal Microsoft account");
        (await menu.Locator(".account-menu-close").IsVisibleAsync()).ShouldBeFalse();

        var system = menu.Locator(".account-theme-choice")
            .Filter(new LocatorFilterOptions { HasText = "System" });
        (await system.GetAttributeAsync("aria-pressed")).ShouldBe("true");

        var dark = menu.Locator(".account-theme-choice")
            .Filter(new LocatorFilterOptions { HasText = "Dark" });
        await dark.ClickAsync();
        await page.WaitForFunctionAsync(
            "() => document.documentElement.dataset.taduliTheme === 'dark'");
        (await dark.GetAttributeAsync("aria-pressed")).ShouldBe("true");
        (await ReadBodyBackgroundAsync(page)).ShouldBe("rgb(23, 19, 31)");
        (await menu.EvaluateAsync<string>(
            "element => getComputedStyle(element).backgroundColor"))
            .ShouldBe("rgb(44, 36, 56)");
        await page.WaitForFunctionAsync(
            "() => getComputedStyle(document.querySelector(" +
            "'.account-theme-choice.is-selected')).backgroundColor === " +
            "'rgb(64, 46, 89)'");
        var darkAccountStyles = await page.EvaluateAsync<Dictionary<string, string>>(
            "() => { const style = selector => getComputedStyle(" +
            "document.querySelector(selector)); return { " +
            "avatarBackground: style('.account-identity-card fluent-avatar').backgroundColor, " +
            "avatarForeground: style('.account-identity-card fluent-avatar').color, " +
            "selectedBackground: style('.account-theme-choice.is-selected').backgroundColor, " +
            "signOutBackground: style('.account-sign-out').backgroundColor, " +
            "signOutForeground: style('.account-sign-out').color }; }");
        darkAccountStyles["avatarBackground"].ShouldBe("rgb(78, 54, 106)");
        darkAccountStyles["avatarForeground"].ShouldBe("rgb(218, 196, 255)");
        darkAccountStyles["selectedBackground"].ShouldBe("rgb(64, 46, 89)");
        darkAccountStyles["signOutBackground"].ShouldBe("rgb(41, 41, 41)");
        darkAccountStyles["signOutForeground"].ShouldBe("rgb(218, 196, 255)");

        var light = menu.Locator(".account-theme-choice")
            .Filter(new LocatorFilterOptions { HasText = "Light" });
        await light.ClickAsync();
        await page.WaitForFunctionAsync(
            "() => document.documentElement.dataset.taduliTheme === 'light'");
        (await ReadBodyBackgroundAsync(page)).ShouldBe("rgb(255, 255, 255)");

        await dark.ClickAsync();
        await page.Keyboard.PressAsync("Escape");
        await menu.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
        });
        await WaitForTriggerFocusAsync(page);

        await trigger.ClickAsync();
        await menu.WaitForAsync();
        await page.Locator("#main-menu .shell-nav-item").First.FocusAsync();
        await page.Keyboard.PressAsync("Escape");
        await menu.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
        });
        await WaitForTriggerFocusAsync(page);

        await trigger.ClickAsync();
        await menu.WaitForAsync();
        await page.Mouse.ClickAsync(20, 120);
        await menu.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
        });
        await WaitForTriggerFocusAsync(page);

        await page.ReloadAsync();
        await WaitForAccountMenuToBecomeInteractiveAsync(page);
        (await page.EvaluateAsync<string>(
            "() => document.documentElement.dataset.taduliTheme"))
            .ShouldBe("dark");
        await trigger.ClickAsync();
        await menu.WaitForAsync();
        (await menu.Locator(".account-theme-choice")
                .Filter(new LocatorFilterOptions { HasText = "Dark" })
                .GetAttributeAsync("aria-pressed"))
            .ShouldBe("true");

        await WaitForElementInsideFocusAsync(page, ".account-menu-panel");
        await page.Keyboard.PressAsync("Escape");
        await menu.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
        });
        var importantNavigation = page.WaitForURLAsync("**/important");
        await page.GetByRole(
                AriaRole.Link,
                new PageGetByRoleOptions { Name = "Important", Exact = true })
            .First
            .ClickAsync();
        await importantNavigation;
        await page.WaitForFunctionAsync(
            "() => document.documentElement.dataset.taduliTheme === 'dark'");
        (await ReadBodyBackgroundAsync(page)).ShouldBe("rgb(23, 19, 31)");

        await page.SetViewportSizeAsync(720, 300);
        await trigger.ClickAsync();
        await menu.WaitForAsync();
        var panelScrolls = await menu.EvaluateAsync<bool>(
            "element => element.scrollHeight > element.clientHeight");
        panelScrolls.ShouldBeTrue();
        var shortViewportSignOut = menu.Locator(".account-sign-out");
        await shortViewportSignOut.ScrollIntoViewIfNeededAsync();
        var signOutBox = await shortViewportSignOut.BoundingBoxAsync();
        signOutBox.ShouldNotBeNull();
        (signOutBox.Y + signOutBox.Height).ShouldBeLessThanOrEqualTo(300);

        await trigger.FocusAsync();
        await page.SetViewportSizeAsync(390, 844);
        await page.WaitForFunctionAsync(
            "() => document.querySelector('#account-menu-panel')" +
            "?.getAttribute('aria-modal') === 'true'");
        await WaitForElementFocusAsync(page, ".account-menu-close");

        await page.SetViewportSizeAsync(720, 300);
        await page.WaitForFunctionAsync(
            "() => document.querySelector('#account-menu-panel')" +
            "?.getAttribute('aria-modal') === 'false'");
        await page.WaitForFunctionAsync(
            "() => { const active = document.activeElement; const panel = " +
            "document.querySelector('#account-menu-panel'); return panel?.contains(active) " +
            "&& getComputedStyle(active).display !== 'none' " +
            "&& active.getClientRects().length > 0; }");
    }

    [Fact]
    public async Task MobileAccountMenuUsesSheetAndSupportsKeyboardSignOut()
    {
        var email = $"account-sheet-{Guid.NewGuid():N}@example.test";
        await using var browser = await OpenBrowserAsync(
            new ViewportSize { Width = 390, Height = 844 },
            ColorScheme.Light);
        var page = await browser.Context.NewPageAsync();

        await SignInAsync(browser.Context, email, "Taylor Kim");
        await NavigateToMyDayAsync(page);

        var trigger = page.Locator("#account-menu-trigger");
        await trigger.ClickAsync();
        var menu = page.Locator("#account-menu-panel");
        await menu.WaitForAsync();
        await page.WaitForFunctionAsync(
            "() => document.querySelector('#account-menu-panel')" +
            "?.getAttribute('aria-modal') === 'true'");
        (await menu.GetAttributeAsync("aria-modal")).ShouldBe("true");
        (await menu.Locator(".account-menu-close").IsVisibleAsync()).ShouldBeTrue();

        var menuBox = await menu.BoundingBoxAsync();
        menuBox.ShouldNotBeNull();
        menuBox.X.ShouldBe(0);
        menuBox.Width.ShouldBe(390);
        (menuBox.Y + menuBox.Height).ShouldBe(844);

        var signOut = menu.Locator(".account-sign-out");
        var signOutBox = await signOut.BoundingBoxAsync();
        signOutBox.ShouldNotBeNull();
        var signOutIsTopmost = await signOut.EvaluateAsync<bool>(
            "element => { const box = element.getBoundingClientRect(); " +
            "const topmost = document.elementFromPoint(" +
            "box.left + box.width / 2, box.top + box.height / 2); " +
            "return topmost === element || element.contains(topmost); }");
        signOutIsTopmost.ShouldBeTrue();

        await WaitForElementFocusAsync(page, ".account-menu-close");
        await page.Keyboard.PressAsync("Shift+Tab");
        await WaitForElementFocusAsync(page, ".account-sign-out");

        await page.Keyboard.PressAsync("Escape");
        await menu.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
        });
        await WaitForTriggerFocusAsync(page);

        await trigger.ClickAsync();
        await menu.WaitForAsync();
        await menu.Locator(".account-menu-close").ClickAsync();
        await menu.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
        });
        await WaitForTriggerFocusAsync(page);

        await trigger.ClickAsync();
        await menu.WaitForAsync();
        await signOut.FocusAsync();
        var signedOutNavigation = page.WaitForURLAsync("**/Account/Login?*");
        await signOut.PressAsync("Enter");
        await signedOutNavigation;
        page.Url.ShouldContain("state=signed-out");
    }

    [Fact]
    public async Task MobileSheetOwnsFocusWhileTaskDetailsAreOpen()
    {
        var email = $"account-drawer-{Guid.NewGuid():N}@example.test";
        await using var browser = await OpenBrowserAsync(
            new ViewportSize { Width = 1440, Height = 900 },
            ColorScheme.Light);
        var page = await browser.Context.NewPageAsync();

        await SignInAsync(browser.Context, email, "Alex Morgan");
        await NavigateToMyDayAsync(page, "suggestion-added");
        await page.GetByLabel("Open details for Review homepage concepts")
            .ClickAsync();
        var drawer = page.Locator(".task-details-drawer");
        await drawer.WaitForAsync();
        await WaitForElementInsideFocusAsync(page, ".task-details-drawer");
        await page.EvaluateAsync(
            "() => { const originalAddEventListener = " +
            "document.addEventListener; globalThis.accountMenuKeydownState = []; " +
            "document.addEventListener = function(type, listener, options) { " +
            "if (type === 'keydown') { " +
            "globalThis.accountMenuKeydownState.push(" +
            "document.querySelector('#account-menu-panel') !== null); } " +
            "return originalAddEventListener.call(this, type, listener, options); }; }");

        var menu = page.Locator("#account-menu-panel");
        await page.Locator("#account-menu-trigger").ClickAsync();
        await menu.WaitForAsync();
        await page.WaitForFunctionAsync(
            "() => globalThis.accountMenuKeydownState.length > 0");
        var keydownRegistrationState =
            await page.EvaluateAsync<bool[]>(
                "() => globalThis.accountMenuKeydownState");
        keydownRegistrationState.ShouldNotBeEmpty();
        keydownRegistrationState[0].ShouldBeFalse();

        await page.Locator("#account-menu-trigger").FocusAsync();

        await page.Keyboard.PressAsync("Escape");
        await menu.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
        });
        (await drawer.CountAsync()).ShouldBe(1);

        await page.Locator("#account-menu-trigger").ClickAsync();
        await menu.WaitForAsync();
        await page.Locator("#account-menu-trigger").FocusAsync();

        await page.SetViewportSizeAsync(390, 844);
        await page.WaitForFunctionAsync(
            "() => document.querySelector('#account-menu-panel')" +
            "?.getAttribute('aria-modal') === 'true' && " +
            "document.querySelector('.task-details-drawer')" +
            "?.getAttribute('aria-modal') === 'false'");
        await WaitForElementInsideFocusAsync(page, ".account-menu-panel");

        for (var index = 0; index < 8; index++)
        {
            await page.Keyboard.PressAsync("Tab");
            var focusRemainsInMenu = await menu.EvaluateAsync<bool>(
                "element => element.contains(document.activeElement)");
            focusRemainsInMenu.ShouldBeTrue();
        }

        await page.Keyboard.PressAsync("Escape");
        await menu.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
        });
        (await drawer.CountAsync()).ShouldBe(1);
        await page.WaitForFunctionAsync(
            "() => document.querySelector('.task-details-drawer')" +
            "?.getAttribute('aria-modal') === 'true'");
        await WaitForElementInsideFocusAsync(page, ".task-details-drawer");

        await page.Locator(".task-details-back").ClickAsync();
        await drawer.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
        });
        await WaitForTriggerFocusAsync(page);
    }

    [Fact]
    public async Task MobileAccountMenuPreservesAccountManagementNavigation()
    {
        var email = $"account-manage-{Guid.NewGuid():N}@example.test";
        await using var browser = await OpenBrowserAsync(
            new ViewportSize { Width = 390, Height = 844 },
            ColorScheme.Light);
        var page = await browser.Context.NewPageAsync();

        await SignInAsync(browser.Context, email, "Alex Morgan");
        await NavigateToMyDayAsync(page);
        await page.Locator("#account-menu-trigger").ClickAsync();
        var menu = page.Locator("#account-menu-panel");
        await menu.WaitForAsync();
        var manageAccount = menu.GetByRole(
            AriaRole.Link,
            new LocatorGetByRoleOptions
            {
                Name = "Manage account for Alex Morgan",
                Exact = true,
            });
        (await manageAccount.GetAttributeAsync("href")).ShouldBe("/Account/Manage");
        await manageAccount.FocusAsync();

        var accountNavigation = page.WaitForURLAsync("**/Account/Manage");
        await manageAccount.PressAsync("Enter");
        await accountNavigation;
        await menu.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached,
        });
        (await page.EvaluateAsync<bool>(
            "() => document.documentElement.classList.contains('account-menu-open')"))
            .ShouldBeFalse();
        await page.GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions
                {
                    Name = "Manage your account",
                    Exact = true,
                })
            .WaitForAsync();
    }

    private async Task<OwnedBrowser> OpenBrowserAsync(
        ViewportSize viewportSize,
        ColorScheme colorScheme)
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
                ColorScheme = colorScheme,
                IgnoreHTTPSErrors = true,
                ViewportSize = viewportSize,
            });

        return new OwnedBrowser(playwright, browser, context);
    }

    private async Task SignInAsync(
        IBrowserContext context,
        string email,
        string displayName)
    {
        var signInUri =
            $"{AspireTestHostFixture.SignInPath}?email={Uri.EscapeDataString(email)}" +
            $"&displayName={Uri.EscapeDataString(displayName)}";
        var response = await context.APIRequest.PostAsync(
            signInUri,
            new APIRequestContextOptions
            {
                Headers = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [AspireTestHostFixture.SignInTokenHeaderName] = fixture.SignInToken,
                },
            });

        response.Status.ShouldBe(204);
    }

    private static async Task NavigateToMyDayAsync(
        IPage page,
        string state = "populated")
    {
        await page.GotoAsync(
            $"/?state={state}",
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await WaitForAccountMenuToBecomeInteractiveAsync(page);
    }

    private static async Task WaitForAccountMenuToBecomeInteractiveAsync(IPage page)
    {
        await using var handle = await page.WaitForFunctionAsync(
            "() => { const root = document.querySelector('.account-menu-control'); " +
            "return root && [...root.querySelectorAll('*')].some(element => " +
            "element.getAttributeNames().some(name => name.startsWith('_bl_'))); }");
    }

    private static async Task WaitForTriggerFocusAsync(IPage page)
    {
        await using var handle = await page.WaitForFunctionAsync(
            "() => { const trigger = document.querySelector('#account-menu-trigger'); " +
            "return document.activeElement === trigger || " +
            "trigger?.shadowRoot?.activeElement != null; }");
    }

    private static async Task WaitForElementFocusAsync(IPage page, string selector)
    {
        await using var handle = await page.WaitForFunctionAsync(
            "selector => { const element = document.querySelector(selector); " +
            "return document.activeElement === element || " +
            "element?.shadowRoot?.activeElement != null; }",
            selector);
    }

    private static async Task WaitForElementInsideFocusAsync(
        IPage page,
        string selector)
    {
        await using var handle = await page.WaitForFunctionAsync(
            "selector => document.querySelector(selector)" +
            "?.contains(document.activeElement) === true",
            selector);
    }

    private static Task<string> ReadBodyBackgroundAsync(IPage page) =>
        page.EvaluateAsync<string>(
            "() => getComputedStyle(document.body).backgroundColor");

    private static Task<Dictionary<string, string>> ReadShellSurfaceStylesAsync(
        IPage page) =>
        page.EvaluateAsync<Dictionary<string, string>>(
            "() => { const controlStyle = selector => { " +
            "const host = document.querySelector(selector); " +
            "const control = host.shadowRoot?.querySelector('a, button, input') ?? host; " +
            "return getComputedStyle(control); }; " +
            "const style = (selector, property) => " +
            "controlStyle(selector)[property]; " +
            "const search = document.querySelector(" +
            "'.desktop-workspace-search fluent-text-input'); " +
            "const searchRoot = search.shadowRoot.querySelector('.root'); " +
            "const searchInput = search.shadowRoot.querySelector('input'); " +
            "return { " +
            "fluentBackground: getComputedStyle(document.documentElement)" +
            ".getPropertyValue('--colorNeutralBackground1').trim(), " +
            "activeNavigationBackground: style(" +
            "'#main-menu .shell-nav-item[href=\"/\"]', 'backgroundColor'), " +
            "inactiveNavigationBackground: style(" +
            "'#main-menu .shell-nav-item[href=\"/important\"]', 'backgroundColor'), " +
            "newListBackground: style('.new-list-nav-button', 'backgroundColor'), " +
            "newListForeground: style('.new-list-nav-button', 'color'), " +
            "searchBackground: getComputedStyle(searchRoot).backgroundColor, " +
            "searchForeground: getComputedStyle(searchInput).color, " +
            "sortBackground: style('[aria-label=\"Sort tasks\"]', 'backgroundColor'), " +
            "sortForeground: style('[aria-label=\"Sort tasks\"]', 'color'), " +
            "accountNavigationBackground: style(" +
            "'#main-menu .account-section .shell-nav-item', 'backgroundColor'), " +
            "accountTriggerBackground: style('#account-menu-trigger', 'backgroundColor'), " +
            "accountTriggerForeground: style('#account-menu-trigger', 'color') }; }");

    private sealed class OwnedBrowser(
        IPlaywright playwright,
        IBrowser browser,
        IBrowserContext context) : IAsyncDisposable
    {
        public IBrowserContext Context { get; } = context;

        public async ValueTask DisposeAsync()
        {
            await Context.CloseAsync();
            await browser.CloseAsync();
            playwright.Dispose();
        }
    }
}
