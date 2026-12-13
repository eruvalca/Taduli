using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Taduli.UI.Features.AppShell;

public sealed partial class WorkspaceSearch(
    NavigationManager navigationManager) : IDisposable
{
    private string Query { get; set; } = string.Empty;

    private string SearchHref => GetSearchHref(Query);

    protected override void OnInitialized()
    {
        Query = GetSearchQuery(navigationManager.ToAbsoluteUri(navigationManager.Uri));
        navigationManager.LocationChanged += HandleLocationChanged;
    }

    private void SubmitSearch()
    {
        navigationManager.NavigateTo(SearchHref);
    }

    private void HandleLocationChanged(object? sender, LocationChangedEventArgs eventArgs)
    {
        Query = GetSearchQuery(new Uri(eventArgs.Location));
        StateHasChanged();
    }

    private static string GetSearchQuery(Uri uri)
    {
        if (!uri.AbsolutePath.EndsWith(
                "/search",
                StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        foreach (var parameter in uri.Query
                     .TrimStart('?')
                     .Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separatorIndex = parameter.IndexOf('=', StringComparison.Ordinal);
            var encodedName = separatorIndex < 0 ? parameter : parameter[..separatorIndex];
            if (!string.Equals(
                    WebUtility.UrlDecode(encodedName),
                    "q",
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return separatorIndex < 0
                ? string.Empty
                : WebUtility.UrlDecode(parameter[(separatorIndex + 1)..])
                    ?? string.Empty;
        }

        return string.Empty;
    }

    private static string GetSearchHref(string query)
    {
        var trimmedQuery = query.Trim();
        return trimmedQuery.Length is 0
            ? "/search"
            : $"/search?q={Uri.EscapeDataString(trimmedQuery)}";
    }

    public void Dispose()
    {
        navigationManager.LocationChanged -= HandleLocationChanged;
    }
}
