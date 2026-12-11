using Microsoft.Playwright;
using Taduli.Testing;

namespace Taduli.EndToEndTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class ListManagementTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task DesktopCreatesRenamesAndDeletesList()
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

        await page.GotoAsync("/lists");
        await page.Locator(".desktop-list-picker")
            .Locator(".new-list-button")
            .ClickAsync();

        await page.GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions { Name = "Create a list", Exact = true })
            .WaitForAsync();
        await page.Locator("fluent-dialog.list-management-dialog .list-dialog-cancel-action")
            .FocusAsync();
        await page.Keyboard.PressAsync("Escape");
        await page.Locator("fluent-dialog.list-management-dialog")
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });

        await page.Locator(".desktop-list-picker")
            .Locator(".new-list-button")
            .ClickAsync();
        await page.Locator("#list-name input").FillAsync("Reading");
        await page.Locator("fluent-dialog.list-management-dialog .list-dialog-primary-action")
            .ClickAsync();

        await page.WaitForURLAsync("**/lists/reading");
        var createdListVisible = await page.Locator("#main-menu")
            .GetByText("Reading", new LocatorGetByTextOptions { Exact = true })
            .IsVisibleAsync();
        createdListVisible.ShouldBeTrue();

        await page.Locator(".list-options-desktop fluent-button")
            .First.ClickAsync();
        await page.Locator("#list-name input").FillAsync("Book notes");
        await page.Locator("fluent-dialog.list-management-dialog .list-dialog-primary-action")
            .ClickAsync();

        await page.WaitForURLAsync("**/lists/book-notes");
        var renamedListVisible = await page.Locator("#main-menu")
            .GetByText("Book notes", new LocatorGetByTextOptions { Exact = true })
            .IsVisibleAsync();
        renamedListVisible.ShouldBeTrue();

        await page.Locator(".list-options-desktop fluent-button")
            .Last.ClickAsync();
        await page.Locator("fluent-dialog.list-management-dialog .list-delete-button")
            .FocusAsync();
        await page.Keyboard.PressAsync("Escape");
        await page.Locator("fluent-dialog.list-management-dialog")
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });

        await page.Locator(".list-options-desktop fluent-button")
            .Last.ClickAsync();
        await page.Locator("fluent-dialog.list-management-dialog .list-delete-button")
            .ClickAsync();

        await page.WaitForURLAsync("**/lists");
        var deletedListVisible = await page.Locator("#main-menu")
            .GetByText("Book notes", new LocatorGetByTextOptions { Exact = true })
            .IsVisibleAsync();
        deletedListVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task MobileUsesListOptionsForRenameAndCancel()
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

        await page.GotoAsync("/lists/shopping");
        await page.Locator(".mobile-list-options-trigger").ClickAsync();
        await page.Locator(".list-options-sheet").WaitForAsync();
        await page.WaitForFunctionAsync(
            "() => document.activeElement === document.querySelector('.rename-list-action')");

        await page.Keyboard.PressAsync("Shift+Tab");
        var cancelFocused = await page.Locator(".mobile-list-sheet-action")
            .Last.EvaluateAsync<bool>(
                "element => element === document.activeElement");
        cancelFocused.ShouldBeTrue();

        await page.Keyboard.PressAsync("Escape");
        await page.Locator(".list-options-sheet").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
        await page.WaitForFunctionAsync(
            "() => document.activeElement === document.querySelector('.mobile-list-options-trigger')");
        var triggerFocused = await page.Locator(".mobile-list-options-trigger")
            .EvaluateAsync<bool>(
                "element => element === document.activeElement");
        triggerFocused.ShouldBeTrue();

        await page.Locator(".mobile-list-options-trigger").ClickAsync();
        await page.SetViewportSizeAsync(1440, 844);
        var tabWasPrevented = await page.EvaluateAsync<bool>(
            "() => { const event = new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true, composed: true }); document.dispatchEvent(event); return event.defaultPrevented; }");
        tabWasPrevented.ShouldBeFalse();
        await page.SetViewportSizeAsync(390, 844);
        await page.Locator(".list-options-sheet-backdrop").ClickAsync();

        await page.Locator(".mobile-list-options-trigger").ClickAsync();
        await page.Locator(".rename-list-action").ClickAsync();

        await page.Locator("#list-name input").FillAsync("Groceries");
        await page.Locator("fluent-dialog.list-management-dialog .list-dialog-primary-action")
            .ClickAsync();

        await page.WaitForURLAsync("**/lists/groceries");
        var heading = page.GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions { Name = "Groceries", Exact = true });
        await heading.WaitForAsync();
        var headingVisible = await heading.IsVisibleAsync();
        headingVisible.ShouldBeTrue();

        await page.Locator(".mobile-list-options-trigger").ClickAsync();
        await page.Locator(".delete-list-action").ClickAsync();
        await page.Locator("fluent-dialog.list-management-dialog .list-dialog-cancel-action")
            .ClickAsync();

        await heading.WaitForAsync();
        var headingStillVisible = await heading.IsVisibleAsync();
        headingStillVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task MyDayMoveAppearsInNewList()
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

        await page.GotoAsync("/lists");
        await page.Locator(".desktop-list-picker .new-list-button").ClickAsync();
        await page.Locator("#list-name input").FillAsync("Reading");
        await page.Locator(".list-dialog-primary-action").ClickAsync();
        await page.WaitForURLAsync("**/lists/reading");

        await page.GetByRole(
                AriaRole.Link,
                new PageGetByRoleOptions { Name = "My Day", Exact = true })
            .ClickAsync();
        await page.GetByLabel("Open details for Review homepage concepts").ClickAsync();
        var listSelect = page.GetByRole(
            AriaRole.Combobox,
            new PageGetByRoleOptions { Name = "Move to list", Exact = true });
        await page.Locator("#task-details-list").ClickAsync();
        await page.Keyboard.PressAsync("r");
        await page.Keyboard.PressAsync("Enter");
        for (var attempt = 0;
             attempt < 20
             && !(await listSelect.InnerTextAsync()).Contains(
                 "Reading",
                 StringComparison.Ordinal);
             attempt++)
        {
            await Task.Delay(
                TimeSpan.FromMilliseconds(50),
                TimeProvider.System,
                TestContext.Current.CancellationToken);
        }

        (await listSelect.InnerTextAsync()).ShouldContain("Reading");

        await page.GetByRole(
                AriaRole.Link,
                new PageGetByRoleOptions { Name = "Reading", Exact = true })
            .ClickAsync();
        await page.WaitForURLAsync("**/lists/reading");
        var movedTask = page.Locator(".list-task-section")
            .GetByLabel("Open details for Review homepage concepts");
        await movedTask.WaitForAsync();
        var movedTaskVisible = await movedTask.IsVisibleAsync();
        movedTaskVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task RenamedListRemainsValidForMyDaySuggestion()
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

        await page.GotoAsync("/lists/work");
        await page.Locator(".list-options-desktop fluent-button")
            .First.ClickAsync();
        await page.Locator("#list-name input").FillAsync("Projects");
        await page.Locator(".list-dialog-primary-action").ClickAsync();
        await page.WaitForURLAsync("**/lists/projects");

        await page.EvaluateAsync(
            "() => { const link = document.createElement('a'); link.href = '/?state=fresh'; document.body.appendChild(link); link.click(); link.remove(); }");
        await page.WaitForURLAsync("**/?state=fresh");
        var suggestion = page.Locator(".suggestion-row")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await suggestion.Locator("fluent-button").ClickAsync();

        await page.GetByRole(
                AriaRole.Link,
                new PageGetByRoleOptions { Name = "Projects", Exact = true })
            .ClickAsync();
        await page.WaitForURLAsync("**/lists/projects");
        await page.Locator(".list-task-section .task-row")
            .Filter(new LocatorFilterOptions
            {
                HasText = "Review homepage concepts Projects · Overdue",
            })
            .WaitForAsync();
    }
}
