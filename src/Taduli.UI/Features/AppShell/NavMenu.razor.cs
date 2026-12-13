using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using Taduli.UI.Features.Lists;
using Icons = Microsoft.FluentUI.AspNetCore.Components.Icons;

namespace Taduli.UI.Features.AppShell;

public sealed partial class NavMenu(
    NavigationManager navigationManager,
    ListCatalog listCatalog) : IDisposable
{
    private bool _showCreateDialog;
    private string? _currentUrl;

    protected override void OnInitialized()
    {
        listCatalog.Changed += HandleListsChanged;
        _currentUrl = navigationManager.ToBaseRelativePath(navigationManager.Uri);
    }

    private static Icon GetListIcon(string listName, bool active)
    {
        if (listName.Equals("Work", StringComparison.OrdinalIgnoreCase))
        {
            return active
                ? new Icons.Filled.Size20.Briefcase()
                : new Icons.Regular.Size20.Briefcase();
        }

        if (listName.Equals("Personal", StringComparison.OrdinalIgnoreCase))
        {
            return active
                ? new Icons.Filled.Size20.Person()
                : new Icons.Regular.Size20.Person();
        }

        if (listName.Equals("Shopping", StringComparison.OrdinalIgnoreCase))
        {
            return active
                ? new Icons.Filled.Size20.Person()
                : new Icons.Regular.Size20.Person();
        }

        return active
            ? new Icons.Filled.Size20.TaskListLtr()
            : new Icons.Regular.Size20.TaskListLtr();
    }

    private void OpenCreateDialog() => _showCreateDialog = true;

    private Task CompleteCreateAsync(ListSummary list)
    {
        _showCreateDialog = false;
        navigationManager.NavigateTo(list.Href);
        return Task.CompletedTask;
    }

    private void CancelCreate() => _showCreateDialog = false;

    private void HandleListsChanged(object? sender, EventArgs eventArgs) =>
        StateHasChanged();

    public void Dispose()
    {
        listCatalog.Changed -= HandleListsChanged;
    }
}
