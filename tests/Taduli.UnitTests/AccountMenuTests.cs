using System.Security.Claims;
using Taduli.SharedKernel.Account;
using Taduli.UI.Features.AppShell.Components;

namespace Taduli.UnitTests;

public sealed class AccountMenuTests
{
    [Fact]
    public void AccountIdentityUsesProvisionedDisplayNameAndEmail()
    {
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                [
                    new Claim(AccountClaimTypes.DisplayName, "Alex Morgan"),
                    new Claim(ClaimTypes.Email, "alex.morgan@example.com"),
                    new Claim(ClaimTypes.Name, "alex.morgan@example.com"),
                ],
                "Test"));

        AccountIdentity.GetDisplayName(principal).ShouldBe("Alex Morgan");
        AccountIdentity.GetEmail(principal).ShouldBe("alex.morgan@example.com");
    }

    [Fact]
    public void AccountIdentityFallsBackToTheIdentityName()
    {
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "fallback@example.com")],
                "Test"));

        AccountIdentity.GetDisplayName(principal).ShouldBe("fallback@example.com");
        AccountIdentity.GetEmail(principal).ShouldBe("fallback@example.com");
    }

    [Theory]
    [InlineData(null, AccountThemePreference.System)]
    [InlineData("unexpected", AccountThemePreference.System)]
    [InlineData("SYSTEM", AccountThemePreference.System)]
    [InlineData("dark", AccountThemePreference.Dark)]
    [InlineData("LIGHT", AccountThemePreference.Light)]
    public void ThemePreferenceParsingNormalizesStoredValues(
        string? storedValue,
        AccountThemePreference expected)
    {
        AccountThemePreferenceExtensions.Parse(storedValue).ShouldBe(expected);
    }

    [Fact]
    public void ThemePreferencesUseStableStorageValues()
    {
        AccountThemePreference.System.ToStorageValue().ShouldBe("system");
        AccountThemePreference.Dark.ToStorageValue().ShouldBe("dark");
        AccountThemePreference.Light.ToStorageValue().ShouldBe("light");
    }
}
