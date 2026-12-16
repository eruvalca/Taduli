using System.Globalization;
using Microsoft.Playwright;
using Taduli.Testing;

namespace Taduli.EndToEndTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class MyDayTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task NewAccountUsesWorkspaceStateThroughNormalMyDayNavigation()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();
        var email = $"my-day-{Guid.NewGuid():N}@example.test";
        var signInResponse = await browser.Context.APIRequest.PostAsync(
            $"{AspireTestHostFixture.SignInPath}?email={Uri.EscapeDataString(email)}",
            new APIRequestContextOptions
            {
                Headers = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [AspireTestHostFixture.SignInTokenHeaderName] =
                        fixture.SignInToken,
                },
            });
        signInResponse.Status.ShouldBe(204);

        await NavigateToAsync(page, "/");
        var firstRunPrompt = page.GetByRole(
            AriaRole.Heading,
            new PageGetByRoleOptions { Name = "Start with one task" });
        await firstRunPrompt.WaitForAsync();
        page.Url.ShouldNotContain("?state=");

        await page.WaitForFunctionAsync(
            "() => document.querySelector('.first-run-tasks .add-task')" +
            "?.getAttributeNames().some(name => name.startsWith('_bl_')) ?? false");
        await page.Locator(".first-run-tasks .add-task").ClickAsync();
        await page.Locator("#quick-add-title input").FillAsync("Plan the first task");
        await page.Locator("#quick-add-title input").PressAsync("Enter");
        await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Plan the first task" })
            .WaitForAsync();

        await NavigateToAsync(page, "/lists");
        await page.WaitForFunctionAsync(
            "() => document.querySelector('.desktop-list-picker .new-list-button')" +
            "?.getAttributeNames().some(name => name.startsWith('_bl_')) ?? false");
        await page.Locator(".desktop-list-picker .new-list-button").ClickAsync();
        await page.Locator("#list-name input:visible").FillAsync("Ideas");
        await page.Locator(".list-dialog-primary-action:visible").ClickAsync();
        await page.WaitForFunctionAsync(
            "() => location.pathname === '/lists/ideas'");
        await NavigateToAsync(page, "/lists/ideas");
        await page.WaitForFunctionAsync(
            "() => document.querySelector('.list-task-section .add-task')" +
            "?.getAttributeNames().some(name => name.startsWith('_bl_')) ?? false");
        await page.Locator(".list-task-section .add-task").ClickAsync();
        await page.Locator("#quick-add-title input").FillAsync("Suggest this task");
        await page.Locator("#quick-add-title input").PressAsync("Enter");
        await page.Locator(".list-task-section .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Suggest this task" })
            .WaitForAsync();

        await NavigateToAsync(page, "/");
        var suggestion = page.Locator(".suggestion-row")
            .Filter(new LocatorFilterOptions { HasText = "Suggest this task" });
        await suggestion.WaitForAsync();
        (await firstRunPrompt.CountAsync()).ShouldBe(0);
        await suggestion.Locator("fluent-button").ClickAsync();
        await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Suggest this task" })
            .WaitForAsync();
        await page.GetByText(
            "2 tasks planned",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();

        await NavigateToAsync(page, "/");
        var persistedTask = page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Suggest this task" });
        await persistedTask.WaitForAsync();
        await persistedTask.Locator(".task-open-button").ClickAsync();
        await page.Locator("#task-details-due input").FillAsync("Tomorrow");
        await page.Locator("#task-details-due input").PressAsync("Tab");
        await page.WaitForFunctionAsync(
            "() => [...document.querySelectorAll('.today-plan-card .task-row')]" +
            ".some(row => row.textContent.includes('Suggest this task') " +
            "&& row.textContent.includes('Tomorrow'))");
        await page.Locator(".task-details-close").ClickAsync();

        await persistedTask.Locator(".task-open-button").ClickAsync();
        await page.Locator(".task-details-drawer .task-delete-button").ClickAsync();
        await persistedTask.WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Detached,
            });
        await page.Locator(".my-day > .undo-feedback fluent-button").ClickAsync();
        await persistedTask.WaitForAsync();

        await NavigateToAsync(page, "/");
        persistedTask = page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Suggest this task" });
        await persistedTask.WaitForAsync();
        (await persistedTask.InnerTextAsync()).ShouldContain("Tomorrow");
    }

    [Fact]
    public async Task PopulatedPlanCompletesTaskAndExposesCompletedList()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/");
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
    public async Task TaskRowCompletionAndReopenCanBeUndone()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/");
        var openTask = page.Locator(".task-row")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await openTask.Locator("fluent-checkbox").ClickAsync();
        await page.GetByText(
            "Task completed",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        await page.Locator(".my-day > .undo-feedback fluent-button").ClickAsync();

        await page.GetByText(
            "2 of 6 complete",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        await openTask.WaitForAsync();

        await openTask.Locator("fluent-checkbox").ClickAsync();
        await page.Locator(".completed-toggle").ClickAsync();
        var completedTask = page.Locator(".task-row.is-completed")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await completedTask.Locator(".task-reopen-button").ClickAsync();
        await page.GetByText(
            "Task reopened",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        await openTask.WaitForAsync();

        await page.Locator(".my-day > .undo-feedback fluent-button").ClickAsync();
        await page.GetByText(
            "3 of 6 complete",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
    }

    [Fact]
    public async Task ReopeningTaskMovesFocusToTaskHeading()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/");
        await WaitForWebAssemblyCacheAsync(page);
        await page.ReloadAsync(
            new PageReloadOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.Locator(".my-day[data-render-host='browser']")
            .WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });
        await page.Locator(".completed-toggle").ClickAsync();
        var completedTask = page.Locator(".task-row.is-completed")
            .Filter(new LocatorFilterOptions { HasText = "Plan the week" });
        var reopenButton = completedTask.Locator(".task-reopen-button");
        await page.WaitForFunctionAsync(
            "() => [...document.querySelectorAll('.task-row.is-completed')]" +
            ".find(task => task.textContent.includes('Plan the week'))" +
            "?.querySelector('.task-reopen-button')" +
            "?.getAttributeNames().some(name => name.startsWith('_bl_')) ?? false");
        await reopenButton.FocusAsync();
        await reopenButton.PressAsync("Enter");

        await page.WaitForFunctionAsync(
            "() => document.querySelector('[data-task-details-focus-fallback]')" +
            " === document.activeElement");
    }

    [Fact]
    public async Task TaskDetailsCompletionAndDeletionCanBeUndone()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/");
        var task = page.Locator(".task-row")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await task.Locator(".task-open-button").ClickAsync();
        await page.Locator(".task-details-drawer .task-complete-button").ClickAsync();
        await page.GetByText(
            "Task completed",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        await WaitForDrawerFocusAsync(page);

        await page.Locator(".task-details-drawer .task-complete-button").ClickAsync();
        await page.Locator(".task-details-drawer .task-complete-button")
            .GetByText("Mark complete", new LocatorGetByTextOptions { Exact = true })
            .WaitForAsync();
        await WaitForDrawerFocusAsync(page);

        await page.Locator(".task-details-drawer .task-complete-button").ClickAsync();
        await page.GetByText(
            "Task completed",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        await page.Locator(".undo-feedback fluent-button").ClickAsync();
        await page.Locator(".task-details-drawer .task-complete-button")
            .GetByText("Mark complete", new LocatorGetByTextOptions { Exact = true })
            .WaitForAsync();
        await WaitForDrawerFocusAsync(page);

        await page.Locator(".task-details-drawer .task-delete-button").ClickAsync();
        await page.GetByText(
            "Task deleted",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        await task.WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
        await page.Locator(".my-day > .undo-feedback fluent-button").ClickAsync();

        await task.WaitForAsync();
        await task.Locator(".importance-button.is-important").WaitForAsync();
    }

    [Fact]
    public async Task MobileDrawerKeepsFocusAfterUndo()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);

        await NavigateToAsync(page, "/");
        await page.Locator(".task-row")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" })
            .Locator(".task-open-button")
            .ClickAsync();
        await page.Locator(".task-details-drawer .task-complete-button").ClickAsync();
        await page.Locator(".task-details-drawer .undo-feedback fluent-button").ClickAsync();
        await page.Locator(".task-details-drawer .task-complete-button")
            .GetByText("Mark complete", new LocatorGetByTextOptions { Exact = true })
            .WaitForAsync();

        var focusRemainsInDrawer = await page.EvaluateAsync<bool>(
            "() => document.querySelector('.task-details-drawer')" +
            "?.contains(document.activeElement) ?? false");
        focusRemainsInDrawer.ShouldBeTrue();
    }

    [Fact]
    public async Task CompletedDayDistinguishesFinishedTasksFromAnEmptyDay()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/");
        foreach (var title in new[]
                 {
                     "Review homepage concepts",
                     "Send notes to the team",
                     "Pick up groceries",
                     "Read 15 pages",
                 })
        {
            var task = page.Locator(".task-section > .task-list .task-row")
                .Filter(new LocatorFilterOptions { HasText = title });
            await task.Locator("fluent-checkbox").ClickAsync();
            await task.WaitForAsync(
                new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
        }

        await page.GetByText(
            "6 of 6 complete",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        var completedMessage = page.GetByText(
            "All tasks complete.",
            new PageGetByTextOptions { Exact = true });
        await completedMessage.WaitForAsync();
        (await completedMessage.IsVisibleAsync()).ShouldBeTrue();
        (await page.GetByText(
            "No tasks yet.",
            new PageGetByTextOptions { Exact = true }).CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task FreshPlanCanAddAndUndoSuggestion()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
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
    public async Task ImportantSuggestionKeepsItsImportanceWhenAdded()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        var suggestion = page.Locator(".suggestion-row")
            .Filter(new LocatorFilterOptions { HasText = "Book annual checkup" });
        await suggestion.Locator("fluent-button").ClickAsync();

        var task = page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Book annual checkup" });
        await task.WaitForAsync();
        var importantAction = task.Locator(".importance-button.is-important");
        await importantAction.WaitForAsync();
        (await importantAction.GetAttributeAsync("aria-label"))
            .ShouldBe("Remove Book annual checkup from important");
    }

    [Fact]
    public async Task FreshPlanKeepsTaskIdentityStableAcrossActions()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        var reviewSuggestion = page.Locator(".suggestion-row")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await reviewSuggestion.Locator("fluent-button").ClickAsync();

        var addedTask = page.Locator(".task-row")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await addedTask.Locator(".importance-button").ClickAsync();
        await addedTask.Locator("fluent-checkbox").ClickAsync();
        await page.Locator(".undo-feedback fluent-button").ClickAsync();
        await page.Locator(".suggestion-feedback fluent-button").ClickAsync();
        await reviewSuggestion.Locator("fluent-button").ClickAsync();

        await page.Locator(".task-row")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" })
            .Locator("fluent-checkbox")
            .ClickAsync();
        await page.Locator(".today-plan-card .completed-toggle").ClickAsync();
        var restoredTask = page.Locator(".task-row.is-completed")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await restoredTask.WaitForAsync();
        await restoredTask.Locator(".importance-button.is-important").WaitForAsync();
        await page.Locator(".today-plan-card .completed-toggle").ClickAsync();

        await page.Locator(".today-plan-card .add-task").ClickAsync();
        var taskTitle = page.Locator("#quick-add-title input");
        await taskTitle.FillAsync("Prepare meeting notes");
        await taskTitle.PressAsync("Enter");
        await page.GetByText(
            "Prepare meeting notes",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        await page.Locator(".suggestion-row")
            .Filter(new LocatorFilterOptions { HasText = "Send revised scope" })
            .Locator("fluent-button")
            .ClickAsync();
        await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Send revised scope" })
            .WaitForAsync();

        var taskRows = page.Locator(".today-plan-card .task-row:visible");
        (await taskRows.CountAsync()).ShouldBe(2);
        await page.Locator(".task-row")
            .Filter(new LocatorFilterOptions { HasText = "Send revised scope" })
            .Locator("fluent-checkbox")
            .ClickAsync();
        await page.Locator(".today-plan-card .completed-toggle").ClickAsync();

        await page.GetByText(
            "3 tasks planned",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        var completedTask = page.Locator(".task-row.is-completed")
            .Filter(new LocatorFilterOptions { HasText = "Send revised scope" });
        await completedTask.WaitForAsync();
        (await completedTask.IsVisibleAsync()).ShouldBeTrue();
    }

    [Fact]
    public async Task NoSuggestionsStateProvidesAUsefulEmptyMessage()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=no-suggestions");

        var message = page.GetByText(
            "No suggestions today",
            new PageGetByTextOptions { Exact = true });
        await message.WaitForAsync();
        (await message.IsVisibleAsync()).ShouldBeTrue();
        (await page.Locator(".suggestion-row fluent-button").CountAsync()).ShouldBe(0);
        (await page.GetByText(
            "Start with one task",
            new PageGetByTextOptions { Exact = true }).CountAsync()).ShouldBe(0);
    }

    [Theory]
    [InlineData(1440, 900, "38px", "25px", "56px")]
    [InlineData(390, 844, "26px", "20px", "50px")]
    public async Task FirstRunStateUsesTheDesignedResponsivePrompt(
        int viewportWidth,
        int viewportHeight,
        string expectedPadding,
        string expectedHeadingSize,
        string expectedActionHeight)
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();
        await page.SetViewportSizeAsync(viewportWidth, viewportHeight);

        await NavigateToAsync(page, "/?state=empty");

        var prompt = page.GetByRole(
            AriaRole.Heading,
            new PageGetByRoleOptions { Name = "Start with one task" });
        await prompt.WaitForAsync();
        (await prompt.IsVisibleAsync()).ShouldBeTrue();
        (await page.GetByText(
            "What’s one thing you’d like to get done today?",
            new PageGetByTextOptions { Exact = true }).IsVisibleAsync()).ShouldBeTrue();
        (await page.Locator(".suggestions-card").CountAsync()).ShouldBe(0);
        (await page.GetByText(
            "Today's plan",
            new PageGetByTextOptions { Exact = true }).CountAsync()).ShouldBe(0);

        var contentPadding = await page.Locator(".first-run-task-content")
            .EvaluateAsync<string>("element => getComputedStyle(element).paddingTop");
        var headingSize = await prompt.EvaluateAsync<string>(
            "element => getComputedStyle(element).fontSize");
        var actionHeight = await page.Locator(".first-run-tasks .add-task")
            .EvaluateAsync<string>("element => getComputedStyle(element).minHeight");

        contentPadding.ShouldBe(expectedPadding);
        headingSize.ShouldBe(expectedHeadingSize);
        actionHeight.ShouldBe(expectedActionHeight);
    }

    [Fact]
    public async Task FirstRunActionTransitionsIntoTheNormalTaskSavingFlow()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=empty");
        await page.Locator(".first-run-tasks .add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Write the first task");
        await input.PressAsync("Enter");

        await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Write the first task" })
            .WaitForAsync();
        await page.GetByText(
            "Added to Tasks and My Day.",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        (await page.Locator(".first-run-task-card").CountAsync()).ShouldBe(0);
        (await page.Locator(".suggestions-card").CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task FirstRunPromptReceivesFocusAfterDeletingFirstTask()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=empty");
        await page.Locator(".first-run-tasks .add-task").ClickAsync();
        await page.Locator("#quick-add-title input").FillAsync("Temporary first task");
        await page.Locator("#quick-add-title input").PressAsync("Enter");

        var task = page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Temporary first task" });
        await task.WaitForAsync();
        await task.Locator(".task-open-button").ClickAsync();
        await page.Locator(".task-details-drawer .task-delete-button").ClickAsync();

        var prompt = page.GetByRole(
            AriaRole.Heading,
            new PageGetByRoleOptions { Name = "Start with one task" });
        await prompt.WaitForAsync();
        await page.WaitForFunctionAsync(
            "() => document.activeElement === " +
            "document.querySelector('#first-run-task-title')");
        (await prompt.EvaluateAsync<bool>(
            "element => element.hasAttribute('data-task-details-focus-fallback')"))
            .ShouldBeTrue();

        await page.Locator(".my-day > .undo-feedback fluent-button").ClickAsync();
        await task.WaitForAsync();
        await page.WaitForFunctionAsync(
            "() => document.activeElement === " +
            "document.querySelector('.planning-heading h2')");
        (await page.GetByRole(
            AriaRole.Heading,
            new PageGetByRoleOptions { Name = "Today's plan" })
            .IsVisibleAsync()).ShouldBeTrue();
    }

    [Fact]
    public async Task QuickAddAndCompletedDisclosureExposeAccessibleState()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        var completedToggle = page.Locator(".completed-toggle");
        (await completedToggle.CountAsync()).ShouldBe(0);

        var suggestion = page.Locator(".suggestion-row")
            .Filter(new LocatorFilterOptions { HasText = "Review homepage concepts" });
        await suggestion.Locator("fluent-button").ClickAsync();
        await page.Locator(".task-row fluent-checkbox").ClickAsync();

        completedToggle = page.Locator(".completed-toggle");
        (await completedToggle.GetAttributeAsync("aria-expanded")).ShouldBe("false");
        (await completedToggle.GetAttributeAsync("aria-controls")).ShouldBe("completed-tasks");
        await completedToggle.ClickAsync();
        await page.Locator("#completed-tasks:not([hidden])").WaitForAsync();
        (await completedToggle.GetAttributeAsync("aria-expanded")).ShouldBe("true");
        (await page.Locator("#completed-tasks").GetAttributeAsync("hidden")).ShouldBeNull();

        await page.Locator(".today-plan-card .add-task").ClickAsync();
        var titleInput = page.Locator("#quick-add-title input");
        await titleInput.PressAsync("Enter");
        var error = page.Locator("#quick-add-title-message");
        await error.GetByText(
            "Task title is required.",
            new LocatorGetByTextOptions { Exact = true }).WaitForAsync();

        var input = page.Locator("#quick-add-title");
        (await input.GetAttributeAsync("aria-invalid")).ShouldBe("true");
        (await input.GetAttributeAsync("aria-describedby"))
            .ShouldNotBeNull()
            .ShouldContain("quick-add-title-message");
        (await error.GetAttributeAsync("role")).ShouldBe("alert");

        await titleInput.FillAsync("A valid task");
        await page.WaitForFunctionAsync(
            "() => document.querySelector('#quick-add-title')?.getAttribute('aria-invalid') === null");
        (await input.GetAttributeAsync("aria-invalid")).ShouldBeNull();
        (await error.GetAttributeAsync("role")).ShouldBeNull();
    }

    [Fact]
    public async Task InlineTaskEntryShowsSavingAndSuccessfulAddStates()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Outline Friday's project update");
        await input.PressAsync("Enter");

        var savingStatus = page.GetByText(
            "Saving task…",
            new PageGetByTextOptions { Exact = true });
        await savingStatus.WaitForAsync();
        (await savingStatus.IsVisibleAsync()).ShouldBeTrue();

        var task = page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Outline Friday's project update" });
        await task.WaitForAsync();
        await page.GetByText(
            "Added to Tasks and My Day.",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        (await page.Locator(".add-task").IsVisibleAsync()).ShouldBeTrue();
    }

    [Fact]
    public async Task InlineTaskEntryCancelsOnEscapeAndSavesOnClickOutside()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Discard this draft");
        await input.PressAsync("Escape");

        await page.Locator(".add-task").WaitForAsync();
        (await page.GetByText(
            "Discard this draft",
            new PageGetByTextOptions { Exact = true }).CountAsync()).ShouldBe(0);

        await page.Locator(".add-task").ClickAsync();
        input = page.Locator("#quick-add-title input");
        await input.FillAsync("Save this draft");
        await page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = "Today's plan" })
            .ClickAsync();

        await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Save this draft" })
            .WaitForAsync();
    }

    [Fact]
    public async Task InlineTaskEntryShowsValidationAfterClickingOutsideEmptyDraft()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        await page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = "Today's plan" })
            .ClickAsync();

        var validation = page.Locator("#quick-add-title-message");
        await validation.GetByText(
            "Task title is required.",
            new LocatorGetByTextOptions { Exact = true }).WaitForAsync();
        (await page.Locator("#quick-add-title").GetAttributeAsync("aria-invalid"))
            .ShouldBe("true");
    }

    [Fact]
    public async Task InlineTaskEntryPreservesMobileDraftForRetry()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);

        await NavigateToAsync(page, "/?state=save-error");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Retry this task");
        await input.PressAsync("Enter");

        await page.GetByText(
            "Couldn't save task",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();
        (await input.InputValueAsync()).ShouldBe("Retry this task");

        await page.Locator(".inline-task-entry__retry fluent-button").ClickAsync();
        await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Retry this task" })
            .WaitForAsync();
    }

    [Fact]
    public async Task InlineTaskEntryPreservesDraftForKeyboardRetry()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=save-error");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Retry by keyboard");
        await input.PressAsync("Enter");
        await page.GetByText(
            "Couldn't save task",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();

        var retryButton = page.Locator(".inline-task-entry__retry fluent-button");
        await retryButton.WaitForAsync();
        (await retryButton.EvaluateAsync<bool>(
            "button => button === document.activeElement")).ShouldBeTrue();

        (await page.Locator(".inline-task-entry__saving").CountAsync()).ShouldBe(0);
        (await retryButton.IsVisibleAsync()).ShouldBeTrue();

        await retryButton.FocusAsync();
        await retryButton.PressAsync("Enter");
        await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Retry by keyboard" })
            .WaitForAsync();
    }

    [Fact]
    public async Task InlineTaskEntrySavesWhenKeyboardFocusLeavesEditor()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Save after keyboard exit");
        await input.PressAsync("Tab");
        await page.Locator(
            ".inline-task-entry__row fluent-button[aria-label='Cancel task entry']")
            .PressAsync("Tab");

        await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Save after keyboard exit" })
            .WaitForAsync();
    }

    [Fact]
    public async Task InlineTaskEntryCanCancelFromRetryWithEscape()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=save-error");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Cancel failed retry");
        await input.PressAsync("Enter");
        await page.GetByText(
            "Couldn't save task",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();

        var retryButton = page.Locator(".inline-task-entry__retry fluent-button");
        await retryButton.FocusAsync();
        await retryButton.PressAsync("Escape");

        await page.Locator(".add-task").WaitForAsync();
        (await page.GetByText(
            "Cancel failed retry",
            new PageGetByTextOptions { Exact = true }).CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task InlineTaskEntryIgnoresSaveAndCancelDuringImeComposition()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("日本語のタスク");

        await input.EvaluateAsync(
            "element => element.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', isComposing: true, bubbles: true }))");
        await input.EvaluateAsync(
            "element => element.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', isComposing: true, bubbles: true }))");
        await page.WaitForTimeoutAsync(200);

        (await input.InputValueAsync()).ShouldBe("日本語のタスク");
        (await page.Locator(".inline-task-entry__saving").CountAsync()).ShouldBe(0);
        (await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "日本語のタスク" })
            .CountAsync()).ShouldBe(0);

        await input.PressAsync("Escape");
        await page.Locator(".add-task").WaitForAsync();
    }

    [Fact]
    public async Task InlineTaskEntryCanCancelOnMobile()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        await page.Locator("#quick-add-title input").FillAsync("Discard this task");
        await page.Locator(".inline-task-entry__row fluent-button[aria-label='Cancel task entry']")
            .ClickAsync();

        await page.Locator(".add-task").WaitForAsync();
        (await page.GetByText(
            "Discard this task",
            new PageGetByTextOptions { Exact = true }).CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task InlineTaskEntryCanTabToCancelWithoutSaving()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Discard by keyboard");
        await input.PressAsync("Tab");

        var cancelButton = page.Locator(
            ".inline-task-entry__row fluent-button[aria-label='Cancel task entry']");
        await cancelButton.WaitForAsync();
        (await cancelButton.EvaluateAsync<bool>("button => button === document.activeElement"))
            .ShouldBeTrue();
        (await page.Locator(".inline-task-entry__saving").CountAsync()).ShouldBe(0);

        await cancelButton.PressAsync("Enter");
        await page.Locator(".add-task").WaitForAsync();
        (await page.GetByText(
            "Discard by keyboard",
            new PageGetByTextOptions { Exact = true }).CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task InlineTaskEntryCanMoveFocusWithinEditorWithoutSaving()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Keep editing this draft");
        await input.PressAsync("Tab");

        var cancelButton = page.Locator(
            ".inline-task-entry__row fluent-button[aria-label='Cancel task entry']");
        await cancelButton.PressAsync("Shift+Tab");

        (await input.InputValueAsync()).ShouldBe("Keep editing this draft");
        (await page.Locator(".inline-task-entry__saving").CountAsync()).ShouldBe(0);
        (await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Keep editing this draft" })
            .CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task InlineTaskEntryCanClickTitleAfterTabbingToCancelWithoutSaving()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Keep this mixed-input draft");
        await input.PressAsync("Tab");

        var cancelButton = page.Locator(
            ".inline-task-entry__row fluent-button[aria-label='Cancel task entry']");
        await cancelButton.WaitForAsync();
        await input.ClickAsync();

        (await input.InputValueAsync()).ShouldBe("Keep this mixed-input draft");
        (await page.Locator(".inline-task-entry__saving").CountAsync()).ShouldBe(0);
        (await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Keep this mixed-input draft" })
            .CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task InlineTaskEntrySavesAfterReturningByPointerThenTabbingOutside()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Save after mixed focus exit");
        await input.PressAsync("Tab");

        await input.ClickAsync();
        await input.PressAsync("Shift+Tab");

        await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Save after mixed focus exit" })
            .WaitForAsync();
    }

    [Fact]
    public async Task InlineTaskEntryDoesNotSaveWhenClickingInsideEditor()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Keep after internal click");
        await page.Locator(".inline-task-entry__guidance").ClickAsync();

        await page.WaitForTimeoutAsync(150);
        (await input.InputValueAsync()).ShouldBe("Keep after internal click");
        (await page.Locator(".inline-task-entry__saving").CountAsync()).ShouldBe(0);
        (await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Keep after internal click" })
            .CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task InlineTaskEntryDoesNotSaveAfterLongTouchInsideEditor()
    {
        await using var browser = await OpenTouchBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").TapAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Keep after long touch");
        var guidance = page.Locator(".inline-task-entry__guidance");
        var box = await guidance.BoundingBoxAsync();
        box.ShouldNotBeNull();
        var touchPoint = new
        {
            x = box.X + (box.Width / 2),
            y = box.Y + (box.Height / 2),
        };
        var cdp = await page.Context.NewCDPSessionAsync(page);
        await cdp.SendAsync(
            "Input.dispatchTouchEvent",
            new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["type"] = "touchStart",
                ["touchPoints"] = new[] { touchPoint },
            });
        await page.WaitForTimeoutAsync(650);
        await cdp.SendAsync(
            "Input.dispatchTouchEvent",
            new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["type"] = "touchEnd",
                ["touchPoints"] = Array.Empty<object>(),
            });

        await page.WaitForTimeoutAsync(250);
        (await input.InputValueAsync()).ShouldBe("Keep after long touch");
        (await page.Locator(".inline-task-entry__saving").CountAsync()).ShouldBe(0);
        (await page.Locator(".today-plan-card .task-row")
            .Filter(new LocatorFilterOptions { HasText = "Keep after long touch" })
            .CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task InlineTaskEntryCanEscapeFromCancelButton()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=fresh");
        await page.Locator(".add-task").ClickAsync();
        await page.Locator("#quick-add-title input").FillAsync("Discard from keyboard");
        await page.Locator("#quick-add-title input").PressAsync("Tab");

        var cancelButton = page.Locator(
            ".inline-task-entry__row fluent-button[aria-label='Cancel task entry']");
        await cancelButton.PressAsync("Escape");

        await page.Locator(".add-task").WaitForAsync();
        (await page.GetByText(
            "Discard from keyboard",
            new PageGetByTextOptions { Exact = true }).CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task InlineTaskEntryShowsValidationAfterClearingFailedDraft()
    {
        await using var browser = await OpenBrowserAsync();
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/?state=save-error");
        await page.Locator(".add-task").ClickAsync();
        var input = page.Locator("#quick-add-title input");
        await input.FillAsync("Retry this task");
        await input.PressAsync("Enter");
        await page.GetByText(
            "Couldn't save task",
            new PageGetByTextOptions { Exact = true }).WaitForAsync();

        await input.FillAsync(string.Empty);
        await input.PressAsync("Enter");

        var validation = page.Locator("#quick-add-title-message");
        await validation.GetByText(
            "Task title is required.",
            new LocatorGetByTextOptions { Exact = true }).WaitForAsync();
        (await page.Locator("#quick-add-title").GetAttributeAsync("aria-describedby"))
            .ShouldNotBeNull()
            .ShouldContain("quick-add-title-message");
        (await page.GetByText(
            "Couldn't save task",
            new PageGetByTextOptions { Exact = true }).CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task BrowserTimeZoneDoesNotChangePrerenderedMyDayDate()
    {
        await using var browser = await OpenBrowserAsync("Pacific/Kiritimati");
        var page = await browser.Context.NewPageAsync();

        await NavigateToAsync(page, "/");
        await WaitForWebAssemblyCacheAsync(page);
        await page.ReloadAsync(
            new PageReloadOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        var browserMyDay = page.Locator(
            ".my-day[data-render-host='browser'][data-date-source='restored']");
        await browserMyDay.WaitForAsync(new LocatorWaitForOptions { Timeout = 60_000 });

        var expectedDate = DateOnly.FromDateTime(DateTime.Today)
            .ToString("dddd, MMMM d", CultureInfo.CurrentCulture);
        var dateLabel = browserMyDay.GetByText(
            expectedDate,
            new LocatorGetByTextOptions { Exact = true });
        await dateLabel.WaitForAsync();
        (await dateLabel.IsVisibleAsync()).ShouldBeTrue();
    }

    private async Task<BrowserSession> OpenBrowserAsync(string? timeZoneId = null)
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
                TimezoneId = timeZoneId,
                ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
            });

        return new BrowserSession(playwright, browser, context);
    }

    private static Task<IJSHandle> WaitForDrawerFocusAsync(IPage page) =>
        page.WaitForFunctionAsync(
            "() => document.querySelector('.task-details-drawer')" +
            "?.contains(document.activeElement) ?? false");

    private async Task<BrowserSession> OpenTouchBrowserAsync()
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
                HasTouch = true,
                IsMobile = true,
                ViewportSize = new ViewportSize { Width = 390, Height = 844 },
            });

        return new BrowserSession(playwright, browser, context);
    }

    private static async Task<IResponse?> NavigateToAsync(IPage page, string url)
    {
        var response = await page.GotoAsync(
            url,
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForFunctionAsync(
            "() => [...(document.querySelector('.my-day')?.querySelectorAll('*') ?? [])].some(element => " +
            "element.getAttributeNames().some(name => name.startsWith('_bl_')))");
        return response;
    }

    private static async Task WaitForWebAssemblyCacheAsync(IPage page)
    {
        await page.WaitForFunctionAsync(
            "() => performance.getEntriesByType('resource').some(entry => " +
            "entry.name.includes('/Taduli.Client.') && entry.name.endsWith('.wasm'))");
        await page.WaitForTimeoutAsync(1_000);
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
