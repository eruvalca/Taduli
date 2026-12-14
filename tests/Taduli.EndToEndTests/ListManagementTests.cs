using Microsoft.Playwright;
using Taduli.Testing;

namespace Taduli.EndToEndTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class ListManagementTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task MobileAndDesktopPickersShowWorkspaceAndDefaultListMetadata()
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
                ViewportSize = new ViewportSize { Width = 390, Height = 900 },
            });
        var page = await context.NewPageAsync();

        await NavigateToListAsync(page, "/lists");
        var eyebrow = page.Locator(".list-hero-copy > span");
        (await eyebrow.TextContentAsync()).ShouldBe("Your workspace");
        await AssertListPickerMetadataAsync(page, ".mobile-list-picker");

        await page.SetViewportSizeAsync(1440, 900);
        await AssertListPickerMetadataAsync(page, ".desktop-list-picker");

        await NavigateToListAsync(page, "/lists/work");
        var selectedListEyebrow = page.Locator(".workspace-view-copy > span");
        (await selectedListEyebrow.TextContentAsync()).ShouldBe("Your workspace");
    }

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

        await NavigateToListAsync(page, "/lists");
        await WaitForBlazorEventAsync(
            page,
            ".desktop-list-picker .new-list-button");
        await page.Locator(".desktop-list-picker")
            .Locator(".new-list-button")
            .ClickAsync();

        await page.GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions { Name = "Create a list", Exact = true })
            .WaitForAsync();
        await WaitForVisibleBlazorEventAsync(page, ".list-dialog-cancel-action");
        await page.Locator(".list-dialog-cancel-action:visible").FocusAsync();
        await page.Keyboard.PressAsync("Escape");
        await page.Locator(".list-management-dialog-scope")
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden });

        await page.Locator(".desktop-list-picker")
            .Locator(".new-list-button")
            .ClickAsync();
        await WaitForVisibleBlazorEventAsync(page, ".list-dialog-primary-action");
        await FillListNameAsync(page, "Reading");
        await page.Locator(".list-dialog-primary-action:visible").ClickAsync();

        await page.WaitForURLAsync("**/lists/reading");
        await WaitForListPageAsync(page);
        var createdListVisible = await page.Locator("#main-menu")
            .GetByText("Reading", new LocatorGetByTextOptions { Exact = true })
            .IsVisibleAsync();
        createdListVisible.ShouldBeTrue();

        await page.Locator(".list-options-desktop fluent-button")
            .First.ClickAsync();
        await WaitForVisibleBlazorEventAsync(page, ".list-dialog-primary-action");
        await FillListNameAsync(page, "Book notes");
        await page.Locator(".list-dialog-primary-action:visible").ClickAsync();

        await page.WaitForURLAsync("**/lists/book-notes");
        await WaitForListPageAsync(page);
        var renamedListVisible = await page.Locator("#main-menu")
            .GetByText("Book notes", new LocatorGetByTextOptions { Exact = true })
            .IsVisibleAsync();
        renamedListVisible.ShouldBeTrue();

        await page.Locator(".add-task").ClickAsync();
        await page.GetByText(
                "Saves to Book notes.",
                new PageGetByTextOptions { Exact = true })
            .WaitForAsync();
        await page.Locator(".inline-task-entry__row fluent-button[aria-label='Cancel task entry']")
            .ClickAsync();

        await WaitForBlazorEventAsync(
            page,
            ".list-options-desktop fluent-button");
        await page.Locator(".list-options-desktop fluent-button")
            .Last.ClickAsync();
        await WaitForVisibleBlazorEventAsync(page, ".list-delete-button");
        await page.Locator(".list-delete-button:visible").FocusAsync();
        await page.Keyboard.PressAsync("Escape");
        await page.Locator(".list-management-dialog-scope")
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden });

        await page.Locator(".list-options-desktop fluent-button")
            .Last.ClickAsync();
        await WaitForVisibleBlazorEventAsync(page, ".list-delete-button");
        await page.Locator(".list-delete-button:visible").ClickAsync();

        await page.WaitForURLAsync("**/lists");
        await WaitForListPageAsync(page);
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

        await NavigateToListAsync(page, "/lists/shopping");
        await WaitForBlazorEventAsync(
            page,
            ".mobile-list-options-trigger");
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
        await WaitForVisibleBlazorEventAsync(page, ".list-dialog-cancel-action");
        await page.Locator(".list-dialog-cancel-action:visible").ClickAsync();
        await page.WaitForFunctionAsync(
            "() => document.activeElement === document.querySelector('.mobile-list-options-trigger')");

        await page.Locator(".mobile-list-options-trigger").ClickAsync();
        await page.Locator(".rename-list-action").ClickAsync();

        await WaitForVisibleBlazorEventAsync(page, ".list-dialog-primary-action");
        await FillListNameAsync(page, "Groceries");
        await page.Locator(".list-dialog-primary-action:visible").ClickAsync();

        await page.WaitForURLAsync("**/lists/groceries");
        await WaitForListPageAsync(page);
        var heading = page.GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions { Name = "Groceries", Exact = true });
        await heading.WaitForAsync();
        var headingVisible = await heading.IsVisibleAsync();
        headingVisible.ShouldBeTrue();

        await page.Locator(".mobile-list-options-trigger").ClickAsync();
        await page.Locator(".delete-list-action").ClickAsync();
        await WaitForVisibleBlazorEventAsync(page, ".list-dialog-cancel-action");
        await page.Locator(".list-dialog-cancel-action:visible").ClickAsync();

        await heading.WaitForAsync();
        var headingStillVisible = await heading.IsVisibleAsync();
        headingStillVisible.ShouldBeTrue();
        await page.WaitForFunctionAsync(
            "() => document.activeElement === document.querySelector('.mobile-list-options-trigger')");
    }

    [Fact]
    public async Task ListTaskCompletionAndReopenMoveFocusToTaskHeading()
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

        await NavigateToListAsync(page, "/lists/shopping");
        var openTask = page.Locator(".list-task-section > .task-list .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Oat milk" });
        var taskCheckbox = openTask.Locator("fluent-checkbox");
        await WaitForBlazorEventAsync(
            page,
            ".list-task-section > .task-list .task-row fluent-checkbox");
        await taskCheckbox.ClickAsync();
        await openTask.WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Detached });

        await page.WaitForFunctionAsync(
            "() => document.activeElement === document.querySelector('#list-tasks-title')");

        await page.Locator(".completed-toggle").ClickAsync();
        var completedTask = page.Locator("#completed-tasks .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Oat milk" });
        await completedTask.Locator(".task-reopen-button").ClickAsync();
        await completedTask.WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Detached });

        await page.WaitForFunctionAsync(
            "() => document.activeElement === document.querySelector('#list-tasks-title')");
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

        await NavigateToListAsync(page, "/lists");
        await WaitForBlazorEventAsync(
            page,
            ".desktop-list-picker .new-list-button");
        await page.Locator(".desktop-list-picker .new-list-button").ClickAsync();
        await WaitForVisibleBlazorEventAsync(page, ".list-dialog-primary-action");
        await FillListNameAsync(page, "Reading");
        await page.Locator(".list-dialog-primary-action:visible").ClickAsync();
        await page.WaitForURLAsync("**/lists/reading");
        await WaitForListPageAsync(page);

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

        await NavigateToListAsync(page, "/lists/work");
        await WaitForBlazorEventAsync(
            page,
            ".list-options-desktop fluent-button");
        await page.Locator(".list-options-desktop fluent-button")
            .First.ClickAsync();
        await WaitForVisibleBlazorEventAsync(page, ".list-dialog-primary-action");
        await FillListNameAsync(page, "Projects");
        await page.Locator(".list-dialog-primary-action:visible").ClickAsync();
        await page.WaitForURLAsync("**/lists/projects");
        await WaitForListPageAsync(page);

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
        await WaitForListPageAsync(page);
        await page.Locator(".list-task-section .task-row")
            .Filter(new LocatorFilterOptions
            {
                HasText = "Review homepage concepts Projects · Overdue",
            })
            .WaitForAsync();
    }

    [Fact]
    public async Task MyDayTaskPersistsAfterNavigationAndUsesRenamedDefaultList()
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

        await NavigateToListAsync(page, "/lists/tasks");
        await WaitForBlazorEventAsync(
            page,
            ".list-options-desktop fluent-button");
        await page.Locator(".list-options-desktop fluent-button")
            .First.ClickAsync();
        await WaitForVisibleBlazorEventAsync(page, ".list-dialog-primary-action");
        await FillListNameAsync(page, "Inbox");
        await page.Locator(".list-dialog-primary-action:visible").ClickAsync();
        await page.WaitForURLAsync("**/lists/inbox");

        await page.GetByRole(
                AriaRole.Link,
                new PageGetByRoleOptions { Name = "My Day", Exact = true })
            .ClickAsync();
        await WaitForMyDayPageAsync(page);
        await WaitForBlazorEventAsync(page, ".add-task");
        await page.Locator(".add-task").ClickAsync();
        await page.GetByText(
                "Saves to Inbox and adds to My Day.",
                new PageGetByTextOptions { Exact = true })
            .WaitForAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Draft release notes");
        await input.PressAsync("Enter");
        await page.GetByText(
                "Added to Inbox and My Day.",
                new PageGetByTextOptions { Exact = true })
            .WaitForAsync();

        await page.GetByRole(
                AriaRole.Link,
                new PageGetByRoleOptions { Name = "All tasks", Exact = true })
            .ClickAsync();
        await page.WaitForURLAsync("**/lists");
        await page.GetByRole(
                AriaRole.Link,
                new PageGetByRoleOptions { Name = "My Day", Exact = true })
            .ClickAsync();
        await WaitForMyDayPageAsync(page);
        await page.Locator(".task-row")
            .Filter(new LocatorFilterOptions { HasText = "Draft release notes" })
            .WaitForAsync();

        await page.GetByRole(
                AriaRole.Link,
                new PageGetByRoleOptions { Name = "Inbox", Exact = true })
            .ClickAsync();
        await page.WaitForURLAsync("**/lists/inbox");
        await WaitForListPageAsync(page);
        await page.Locator(".list-task-section")
            .GetByText("Draft release notes", new LocatorGetByTextOptions { Exact = true })
            .WaitForAsync();
    }

    private static async Task AssertListPickerMetadataAsync(
        IPage page,
        string pickerSelector)
    {
        var picker = page.Locator($"{pickerSelector} .list-picker");
        await picker.WaitForAsync();
        var pickerVisible = await picker.IsVisibleAsync();
        pickerVisible.ShouldBeTrue();

        (await picker.GetAttributeAsync("aria-label")).ShouldBe("My lists");

        var defaultList = picker.Locator(
            ".list-picker-item[href='/lists/tasks']");
        await defaultList.WaitForAsync();
        (await defaultList.GetAttributeAsync("aria-label"))
            .ShouldBe("Tasks Default list");
        (await defaultList.InnerTextAsync()).ShouldContain("Default list");

        var workList = picker.Locator(
            ".list-picker-item[href='/lists/work']");
        await workList.WaitForAsync();
        (await workList.GetAttributeAsync("aria-label"))
            .ShouldBe("Work 3 open tasks");
        (await workList.InnerTextAsync()).ShouldContain("3 open tasks");
    }

    private static async Task NavigateToListAsync(IPage page, string url)
    {
        await page.GotoAsync(
            url,
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await WaitForListPageAsync(page);
    }

    private static Task<IJSHandle> WaitForListPageAsync(IPage page) =>
        WaitForInteractiveAreaAsync(page, ".list-management-page");

    private static Task<IJSHandle> WaitForMyDayPageAsync(IPage page) =>
        WaitForInteractiveAreaAsync(page, ".my-day");

    private static Task<IJSHandle> WaitForInteractiveAreaAsync(
        IPage page,
        string selector) =>
        page.WaitForFunctionAsync(
            "selector => { const root = document.querySelector(selector); " +
            "return root && [...root.querySelectorAll('*')].some(element => " +
            "element.getAttributeNames().some(name => name.startsWith('_bl_'))); }",
            selector);

    private static Task<IJSHandle> WaitForBlazorEventAsync(
        IPage page,
        string selector) =>
        page.WaitForFunctionAsync(
            "selector => { const element = document.querySelector(selector); " +
            "return element && element.getAttributeNames().some(name => " +
            "name.startsWith('_bl_')); }",
            selector);

    private static async Task FillListNameAsync(IPage page, string value)
    {
        await WaitForVisibleBlazorEventAsync(page, "#list-name");
        await page.Locator("#list-name input:visible").FillAsync(value);
        await page.WaitForFunctionAsync(
            "expectedValue => [...document.querySelectorAll('#list-name')].some(" +
            "element => element.getClientRects().length > 0 && " +
            "element.getAttribute('current-value') === expectedValue)",
            value);
    }

    private static Task<IJSHandle> WaitForVisibleBlazorEventAsync(
        IPage page,
        string selector) =>
        page.WaitForFunctionAsync(
            "selector => [...document.querySelectorAll(selector)].some(element => " +
            "element.getClientRects().length > 0 && " +
            "element.getAttributeNames().some(name => name.startsWith('_bl_')))",
            selector);
}
