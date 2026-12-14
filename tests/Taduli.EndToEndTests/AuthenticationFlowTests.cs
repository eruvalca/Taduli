using Microsoft.Playwright;
using Taduli.Testing;

namespace Taduli.EndToEndTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class AuthenticationFlowTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task CanSignInViewProtectedPageSignOutAndLoseAccess()
    {
        var email = $"e2e-{Guid.NewGuid():N}@example.test";
        using var discoveryClient = fixture.CreateHttpClient();
        var baseUri = discoveryClient.BaseAddress.ShouldNotBeNull();

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions
            {
                Headless = true,
            });
        await using var context = await browser.NewContextAsync(
            new BrowserNewContextOptions
            {
                BaseURL = baseUri.AbsoluteUri,
                IgnoreHTTPSErrors = true,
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

        await page.GotoAsync("/auth");
        var authenticatedHeadingVisible = await page
            .GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions { Name = "You are authenticated" })
            .IsVisibleAsync();
        authenticatedHeadingVisible.ShouldBeTrue();
        (await page.ContentAsync()).ShouldContain(email);

        await page.WaitForFunctionAsync(
            "() => { const root = document.querySelector('.account-menu-control'); " +
            "return root && [...root.querySelectorAll('*')].some(element => " +
            "element.getAttributeNames().some(name => name.startsWith('_bl_'))); }");
        await page.Locator("#account-menu-trigger").ClickAsync();
        await page.Locator("#account-menu-panel").WaitForAsync();
        var logoutControl = page.Locator(
            "form[action$='Account/Logout'] > fluent-button:visible");
        (await logoutControl.CountAsync()).ShouldBeGreaterThan(0);
        await logoutControl.First.ClickAsync();

        page.Url.ShouldContain("/Account/Login");
        page.Url.ShouldContain("state=signed-out");
        var signedOutCopy = await page.Locator(".sign-in-card").InnerTextAsync();
        signedOutCopy.ShouldContain("You’re signed out");
        signedOutCopy.ShouldContain(
            "Sign in with your personal Microsoft account to return to Taduli. Work or school accounts aren’t supported.");
        signedOutCopy.ShouldNotContain("New to Taduli?");
        (await page.GetByRole(AriaRole.Alert).CountAsync()).ShouldBe(0);
        (await page.Locator("input[name='ReturnUrl']").GetAttributeAsync("value"))
            .ShouldBe("/auth");

        await page.GotoAsync("/auth");
        page.Url.ShouldContain("/Account/Login");
        var loginHeadingVisible = await page
            .GetByRole(
                AriaRole.Heading,
                new PageGetByRoleOptions { Name = "Sign in to Taduli" })
            .IsVisibleAsync();
        loginHeadingVisible.ShouldBeTrue();
        var microsoftSignInButtonVisible = await page
            .GetByText(
                "Sign in with Microsoft",
                new PageGetByTextOptions { Exact = true })
            .IsVisibleAsync();
        microsoftSignInButtonVisible.ShouldBeTrue();
        (await page.Locator("#account-menu-trigger").CountAsync()).ShouldBe(0);
        var brandPaddingTop = await page.Locator(".sign-in-brand")
            .EvaluateAsync<string>("element => getComputedStyle(element).paddingTop");
        brandPaddingTop.ShouldBe("60px");
        var microsoftLogoColor = await page.Locator(".microsoft-logo span").First
            .EvaluateAsync<string>("element => getComputedStyle(element).backgroundColor");
        microsoftLogoColor.ShouldBe("rgb(242, 80, 34)");

        await page.GotoAsync("/Account/Login?state=canceled&ReturnUrl=%2Fauth");
        (await page.GetByRole(AriaRole.Alert).InnerTextAsync())
            .ShouldContain("Sign-in canceled");
        (await page.Locator("input[name='ReturnUrl']").GetAttributeAsync("value"))
            .ShouldBe("/auth");

        await page.GotoAsync("/Account/Login?state=unsupported");
        var unsupportedCopy = await page.Locator(".sign-in-card").InnerTextAsync();
        unsupportedCopy.ShouldContain("Sign in to Taduli");
        unsupportedCopy.ShouldContain(
            "Only personal Microsoft accounts can sign in to Taduli.");
        unsupportedCopy.ShouldContain("Work or school account not supported");
        unsupportedCopy.ShouldContain(
            "Try again and choose a personal Microsoft account when Microsoft asks.");
        unsupportedCopy.ShouldNotContain("New to Taduli?");
        var unsupportedIconStyle = await page.Locator(".sign-in-state-icon")
            .EvaluateAsync<string>(
                "element => { const style = getComputedStyle(element); " +
                "return `${style.width} ${style.height} ${style.color}`; }");
        unsupportedIconStyle.ShouldBe("20px 20px rgb(169, 31, 193)");

        await page.GotoAsync(
            "/Account/Login?state=retry&ReturnUrl=%2Fauth");
        var retryCopy = await page.Locator(".sign-in-card").InnerTextAsync();
        retryCopy.ShouldContain("Sign in again");
        retryCopy.ShouldContain(
            "Use the same personal Microsoft account to get back to your tasks.");
        retryCopy.ShouldContain("Your session expired");
        retryCopy.ShouldContain("Your saved tasks are still in your account.");
        retryCopy.ShouldNotContain("New to Taduli?");
        (await page.Locator("input[name='ReturnUrl']").GetAttributeAsync("value"))
            .ShouldBe("/auth");

        await page.GotoAsync("/Account/Login?state=failed");
        var failedState = await page.GetByRole(AriaRole.Alert).InnerTextAsync();
        failedState.ShouldContain("We couldn't sign you in");
        failedState.ShouldContain(
            "Check your connection, then try signing in with Microsoft again.");
    }
}
