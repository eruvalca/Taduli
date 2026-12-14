namespace Taduli.UI.Features.AppShell.Components;

public static class AccountThemePreferenceExtensions
{
    public static AccountThemePreference Parse(string? value)
    {
        if (string.Equals(value, "dark", StringComparison.OrdinalIgnoreCase))
        {
            return AccountThemePreference.Dark;
        }

        if (string.Equals(value, "light", StringComparison.OrdinalIgnoreCase))
        {
            return AccountThemePreference.Light;
        }

        return AccountThemePreference.System;
    }

    public static string ToStorageValue(this AccountThemePreference preference) =>
        preference switch
        {
            AccountThemePreference.System => "system",
            AccountThemePreference.Dark => "dark",
            AccountThemePreference.Light => "light",
            _ => throw new ArgumentOutOfRangeException(
                nameof(preference),
                preference,
                message: null),
        };
}
