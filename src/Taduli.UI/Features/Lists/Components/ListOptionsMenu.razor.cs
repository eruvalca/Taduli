using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Taduli.UI.Features.Lists.Components;

public sealed partial class ListOptionsMenu
{
    private bool _isSheetOpen;

    [Parameter]
    [EditorRequired]
    public ListSummary List { get; set; } = new(
        Id: Guid.Empty,
        Name: string.Empty,
        RouteName: string.Empty,
        IsDefault: false,
        TaskCount: 0,
        OpenTaskCount: 0);

    [Parameter]
    public EventCallback OnRename { get; set; }

    [Parameter]
    public EventCallback OnDelete { get; set; }

    private string OptionsLabel => $"List options for {List.Name}";

    private Task NotifyRenameAsync() => OnRename.InvokeAsync();

    private Task NotifyDeleteAsync() => OnDelete.InvokeAsync();

    private void OpenSheet() => _isSheetOpen = true;

    private void CloseSheet() => _isSheetOpen = false;

    private async Task HandleRenameAsync()
    {
        _isSheetOpen = false;
        await NotifyRenameAsync();
    }

    private async Task HandleDeleteAsync()
    {
        _isSheetOpen = false;
        await NotifyDeleteAsync();
    }

    private Task HandleSheetKeyDownAsync(KeyboardEventArgs args)
    {
        if (args.Key.Equals("Escape", StringComparison.OrdinalIgnoreCase))
        {
            CloseSheet();
        }

        return Task.CompletedTask;
    }
}
