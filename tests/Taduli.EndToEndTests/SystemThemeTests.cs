using Microsoft.Playwright;
using Taduli.Testing;

namespace Taduli.EndToEndTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class SystemThemeTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task DarkSystemThemeUsesReadableSurfacesAtEveryBreakpoint()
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
                ColorScheme = ColorScheme.Dark,
                IgnoreHTTPSErrors = true,
            });
        var page = await context.NewPageAsync();

        foreach (var viewport in new[]
                 {
                     new ViewportSize { Width = 1440, Height = 900 },
                     new ViewportSize { Width = 700, Height = 900 },
                     new ViewportSize { Width = 390, Height = 844 },
                 })
        {
            await page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            await NavigateToMyDayAsync(page);

            var colors = await ReadWorkspaceColorsAsync(page);
            colors["bodyBackground"].ShouldBe("rgb(23, 19, 31)");
            colors["headerBackground"].ShouldBe("rgb(34, 28, 44)");
            colors["sidebarBackground"].ShouldBe("rgb(34, 28, 44)");
            colors["brandMarkBackground"].ShouldBe("rgb(121, 82, 189)");
            colors["brandForeground"].ShouldBe("rgb(242, 237, 249)");
            colors["taskBackground"].ShouldBe("rgb(34, 28, 44)");
            colors["taskBorder"].ShouldBe("rgb(65, 53, 78)");
            colors["taskTitle"].ShouldBe("rgb(242, 237, 249)");
            colors["taskMeta"].ShouldBe("rgb(198, 187, 210)");
            colors["progressBackground"].ShouldBe("rgb(34, 28, 44)");
            colors["progressTitle"].ShouldBe("rgb(242, 237, 249)");
            colors["addTaskBackground"].ShouldBe("rgb(41, 33, 51)");
            colors["addTaskBorder"].ShouldBe("rgb(92, 71, 118)");
            if (viewport.Width <= 640)
            {
                colors["mobileNavBackground"].ShouldBe("rgb(34, 28, 44)");
            }
        }

        await page.SetViewportSizeAsync(390, 844);
        await VerifyReconnectButtonHoverContrastAsync(page, "#components-reconnect-button");
        await VerifyReconnectButtonHoverContrastAsync(page, "#components-resume-button");

        await page.GetByLabel("Open details for Review homepage concepts").ClickAsync();
        await page.Locator(".task-details-drawer").WaitForAsync();
        var drawerColors = await page.EvaluateAsync<Dictionary<string, string>>(
            "() => { const style = (selector, property) => " +
            "getComputedStyle(document.querySelector(selector))[property]; " +
            "return { surface: style('.task-details-drawer', 'backgroundColor'), " +
            "title: style('.task-details-header h2', 'color'), " +
            "actions: style('.task-details-actions', 'backgroundColor') }; }");
        drawerColors["surface"].ShouldBe("rgb(34, 28, 44)");
        drawerColors["title"].ShouldBe("rgb(242, 237, 249)");
        drawerColors["actions"].ShouldBe("rgb(44, 36, 56)");
        await VerifyTaskDetailsPrimaryActionAsync(
            page,
            "rgb(121, 82, 189)",
            "rgb(134, 100, 193)",
            "rgb(103, 70, 165)");

        await page.GotoAsync(
            "/lists/shopping",
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForFunctionAsync(
            "() => { const root = document.querySelector('.list-management-page'); " +
            "return root && [...root.querySelectorAll('*')].some(element => " +
            "element.getAttributeNames().some(name => name.startsWith('_bl_'))); }");
        await page.Locator(".mobile-list-options-trigger").ClickAsync();
        await page.Locator(".list-options-sheet").WaitForAsync();
        var sheetBackground = await page.Locator(".list-options-sheet")
            .EvaluateAsync<string>("element => getComputedStyle(element).backgroundColor");
        sheetBackground.ShouldBe("rgb(34, 28, 44)");

        await page.Locator(".rename-list-action").ClickAsync();
        await page.Locator(".list-dialog-cancel-action:visible").WaitForAsync();
        var dialog = page.Locator(".list-management-dialog").Last;
        var dialogBackground = await dialog
            .EvaluateAsync<string>("element => getComputedStyle(element).backgroundColor");
        dialogBackground.ShouldBe("rgb(34, 28, 44)");

        await page.Locator(".list-dialog-cancel-action:visible").ClickAsync();
        await page.Locator(".list-management-dialog-scope")
            .WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Hidden,
            });
        await page.Locator(".mobile-list-options-trigger").ClickAsync();
        await page.Locator(".delete-list-action").ClickAsync();
        var deleteButton = page.Locator(".list-delete-button:visible");
        await deleteButton.WaitForAsync();
        var deleteButtonContrast = await ReadContrastAsync(deleteButton);
        deleteButtonContrast.ShouldBeGreaterThanOrEqualTo(4.5);

        await page.GotoAsync(
            "/Account/Login",
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        var loginColors = await page.EvaluateAsync<Dictionary<string, string>>(
            "() => { const style = (selector, property) => " +
            "getComputedStyle(document.querySelector(selector))[property]; " +
            "return { panel: style('.sign-in-panel', 'backgroundColor'), " +
            "title: style('.sign-in-card h1', 'color'), " +
            "help: style('.sign-in-description', 'color'), " +
            "newUser: style('.sign-in-new', 'backgroundColor') }; }");
        loginColors["panel"].ShouldBe("rgb(34, 28, 44)");
        loginColors["title"].ShouldBe("rgb(242, 237, 249)");
        loginColors["help"].ShouldBe("rgb(198, 187, 210)");
        loginColors["newUser"].ShouldBe("rgb(41, 33, 51)");

        var email = $"theme-{Guid.NewGuid():N}@example.test";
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

        await page.GotoAsync(
            "/Account/Manage",
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        var accountHeading = await page.Locator("h1").First
            .EvaluateAsync<string>("element => getComputedStyle(element).color");
        accountHeading.ShouldBe("rgb(242, 237, 249)");
    }

    [Fact]
    public async Task LightSystemThemePreservesExistingWorkspaceColors()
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
                ColorScheme = ColorScheme.Light,
                IgnoreHTTPSErrors = true,
                ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
            });
        var page = await context.NewPageAsync();
        await NavigateToMyDayAsync(page);

        var colors = await ReadWorkspaceColorsAsync(page);
        colors["bodyBackground"].ShouldBe("rgb(255, 255, 255)");
        colors["headerBackground"].ShouldBe("rgb(255, 255, 255)");
        colors["sidebarBackground"].ShouldBe("rgb(255, 255, 255)");
        colors["brandMarkBackground"].ShouldBe("rgb(99, 65, 174)");
        colors["brandForeground"].ShouldBe("rgb(37, 26, 53)");
        colors["taskBackground"].ShouldBe("rgb(255, 255, 255)");
        colors["taskBorder"].ShouldBe("rgb(231, 224, 239)");
        colors["taskTitle"].ShouldBe("rgb(37, 26, 53)");
        colors["taskMeta"].ShouldBe("rgb(101, 91, 115)");
        colors["progressBackground"].ShouldBe("rgb(255, 255, 255)");
        colors["addTaskBackground"].ShouldBe("rgb(255, 255, 255)");
        colors["addTaskBorder"].ShouldBe("rgb(231, 224, 239)");

        await page.GetByLabel("Open details for Review homepage concepts").ClickAsync();
        await page.Locator(".task-details-drawer").WaitForAsync();
        var drawerActionsBackground = await page.Locator(".task-details-actions")
            .EvaluateAsync<string>("element => getComputedStyle(element).backgroundColor");
        drawerActionsBackground.ShouldBe("rgb(255, 255, 255)");
        await VerifyTaskDetailsPrimaryActionAsync(
            page,
            "rgb(105, 65, 198)",
            "rgb(81, 49, 142)",
            "rgb(76, 52, 130)");

        await page.GotoAsync(
            "/Account/Login",
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        var loginColors = await page.EvaluateAsync<Dictionary<string, string>>(
            "() => { const style = (selector, property) => " +
            "getComputedStyle(document.querySelector(selector))[property]; " +
            "return { panel: style('.sign-in-panel', 'backgroundColor'), " +
            "title: style('.sign-in-card h1', 'color'), " +
            "help: style('.sign-in-description', 'color'), " +
            "newUser: style('.sign-in-new', 'backgroundColor') }; }");
        loginColors["panel"].ShouldBe("rgb(255, 255, 255)");
        loginColors["title"].ShouldBe("rgb(37, 26, 53)");
        loginColors["help"].ShouldBe("rgb(101, 91, 115)");
        loginColors["newUser"].ShouldBe("rgb(245, 242, 250)");
    }

    private static async Task NavigateToMyDayAsync(IPage page)
    {
        await page.GotoAsync(
            "/",
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForFunctionAsync(
            "() => { const root = document.querySelector('.my-day'); " +
            "return root && [...root.querySelectorAll('*')].some(element => " +
            "element.getAttributeNames().some(name => name.startsWith('_bl_'))); }");
    }

    private static async Task VerifyTaskDetailsPrimaryActionAsync(
        IPage page,
        string expectedBackground,
        string expectedHoverBackground,
        string expectedPressedBackground)
    {
        var button = page.Locator(".task-complete-button");
        await button.WaitForAsync();

        (await ReadBackgroundColorAsync(button)).ShouldBe(expectedBackground);
        (await ReadContrastAsync(button)).ShouldBeGreaterThanOrEqualTo(4.5);

        await button.HoverAsync();
        await WaitForBackgroundColorAsync(page, expectedHoverBackground);
        (await ReadBackgroundColorAsync(button)).ShouldBe(expectedHoverBackground);
        (await ReadContrastAsync(button)).ShouldBeGreaterThanOrEqualTo(4.5);

        await page.Mouse.DownAsync();
        await WaitForBackgroundColorAsync(page, expectedPressedBackground);
        (await ReadBackgroundColorAsync(button)).ShouldBe(expectedPressedBackground);
        (await ReadContrastAsync(button)).ShouldBeGreaterThanOrEqualTo(4.5);
        await page.Mouse.UpAsync();

        await button.FocusAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        await page.Keyboard.PressAsync("Tab");
        var focusStyle = await ReadInteractionStyleAsync(button);
        focusStyle["boxShadow"].ShouldNotBe("none", StringComparer.Ordinal);
        focusStyle["opacity"].ShouldBe("1");

        await button.EvaluateAsync("element => element.setAttribute('disabled', '')");
        var disabledStyle = await ReadInteractionStyleAsync(button);
        disabledStyle["backgroundColor"].ShouldNotBe(
            "rgba(0, 0, 0, 0)",
            StringComparer.Ordinal);
        disabledStyle["color"].ShouldNotBe(
            disabledStyle["backgroundColor"],
            StringComparer.Ordinal);
        disabledStyle["cursor"].ShouldBe("not-allowed");
        disabledStyle["opacity"].ShouldBe("1");
        await button.EvaluateAsync("element => element.removeAttribute('disabled')");
    }

    private static Task<string> ReadBackgroundColorAsync(ILocator locator) =>
        locator.EvaluateAsync<string>(
            "element => getComputedStyle(element).backgroundColor");

    private static async Task WaitForBackgroundColorAsync(
        IPage page,
        string expectedBackground)
    {
        await using var handle = await page.WaitForFunctionAsync(
            "expected => getComputedStyle(document.querySelector(" +
            "'.task-complete-button')).backgroundColor === expected",
            expectedBackground);
    }

    private static Task<Dictionary<string, string>> ReadInteractionStyleAsync(
        ILocator locator) =>
        locator.EvaluateAsync<Dictionary<string, string>>(
            "element => { const style = getComputedStyle(element); return { " +
            "backgroundColor: style.backgroundColor, color: style.color, " +
            "boxShadow: style.boxShadow, cursor: style.cursor, " +
            "opacity: style.opacity }; }");

    private static async Task VerifyReconnectButtonHoverContrastAsync(
        IPage page,
        string selector)
    {
        await page.EvaluateAsync(
            "selector => { const dialog = document.querySelector(" +
            "'#components-reconnect-modal'); dialog.className = " +
            "selector.includes('resume') ? 'components-reconnect-paused' : " +
            "'components-reconnect-failed'; dialog.open = true; }",
            selector);
        var button = page.Locator(selector);
        await button.HoverAsync(
            new LocatorHoverOptions { Force = true });
        (await ReadContrastAsync(button)).ShouldBeGreaterThanOrEqualTo(4.5);
        await page.EvaluateAsync(
            "() => { const dialog = document.querySelector(" +
            "'#components-reconnect-modal'); dialog.open = false; dialog.className = ''; }");
    }

    private static Task<double> ReadContrastAsync(ILocator locator) =>
        locator.EvaluateAsync<double>(
            "element => { const style = getComputedStyle(element); " +
            "const rgb = value => value.match(/\\d+/g).slice(0, 3).map(Number); " +
            "const luminance = value => rgb(value).map(channel => { " +
            "const normalized = channel / 255; " +
            "return normalized <= 0.04045 ? normalized / 12.92 : " +
            "((normalized + 0.055) / 1.055) ** 2.4; }).reduce(" +
            "(sum, channel, index) => sum + channel * [0.2126, 0.7152, 0.0722][index], 0); " +
            "const foreground = luminance(style.color); " +
            "const background = luminance(style.backgroundColor); " +
            "return (Math.max(foreground, background) + 0.05) / " +
            "(Math.min(foreground, background) + 0.05); }");

    private static Task<Dictionary<string, string>> ReadWorkspaceColorsAsync(
        IPage page) =>
        page.EvaluateAsync<Dictionary<string, string>>(
            "() => { const style = (selector, property) => " +
            "getComputedStyle(document.querySelector(selector))[property]; " +
            "return { bodyBackground: style('body', 'backgroundColor'), " +
            "headerBackground: style('.app-header', 'backgroundColor'), " +
            "sidebarBackground: style('#main-menu', 'backgroundColor'), " +
            "brandMarkBackground: style('.brand-mark', 'backgroundColor'), " +
            "brandForeground: style('.brand-name', 'color'), " +
            "taskBackground: style('.task-row', 'backgroundColor'), " +
            "taskBorder: style('.task-row', 'borderTopColor'), " +
            "taskTitle: style('.task-details strong', 'color'), " +
            "taskMeta: style('.task-details span', 'color'), " +
            "progressBackground: style('.progress-card', 'backgroundColor'), " +
            "progressTitle: style('.progress-copy strong', 'color'), " +
            "addTaskBackground: style('.add-task', 'backgroundColor'), " +
            "addTaskBorder: style('.add-task', 'borderTopColor'), " +
            "mobileNavBackground: style('.mobile-nav', 'backgroundColor') }; }");
}
