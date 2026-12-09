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

        var logoutControl = page.Locator(
            "form[action$='Account/Logout'] > fluent-button:visible");
        (await logoutControl.CountAsync()).ShouldBeGreaterThan(0);
        await logoutControl.First.ClickAsync();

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
        (await page.GetByRole(AriaRole.Alert).InnerTextAsync())
            .ShouldContain("This account isn't supported");

        await page.GotoAsync("/Account/Login?state=retry");
        (await page.GetByRole(AriaRole.Alert).InnerTextAsync())
            .ShouldContain("Sign in again");
    }
}
