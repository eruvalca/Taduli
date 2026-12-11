using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Taduli.UI.Features.Lists.Components;

public sealed partial class ListOptionsMenu(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private readonly ListOptionsMenuInterop _interop = new(jsRuntime);
    private ElementReference _rootElement;
    private bool _isSheetOpen;
    private bool _wasSheetOpen;
    private bool _restoreFocusAfterClose = true;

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
    public EventCallback<bool> OnRename { get; set; }

    [Parameter]
    public EventCallback<bool> OnDelete { get; set; }

    private string OptionsLabel => $"List options for {List.Name}";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_isSheetOpen == _wasSheetOpen)
        {
            return;
        }

        _wasSheetOpen = _isSheetOpen;
        await _interop.SyncAsync(
            _rootElement,
            _isSheetOpen,
            _restoreFocusAfterClose);
    }

    private Task NotifyDesktopRenameAsync() => OnRename.InvokeAsync(false);

    private Task NotifyDesktopDeleteAsync() => OnDelete.InvokeAsync(false);

    private void OpenSheet()
    {
        _restoreFocusAfterClose = true;
        _isSheetOpen = true;
    }

    private void CloseSheet()
    {
        _restoreFocusAfterClose = true;
        _isSheetOpen = false;
    }

    private async Task HandleRenameAsync()
    {
        _restoreFocusAfterClose = false;
        _isSheetOpen = false;
        await OnRename.InvokeAsync(true);
    }

    private async Task HandleDeleteAsync()
    {
        _restoreFocusAfterClose = false;
        _isSheetOpen = false;
        await OnDelete.InvokeAsync(true);
    }

    private Task HandleSheetKeyDownAsync(KeyboardEventArgs args)
    {
        if (args.Key.Equals("Escape", StringComparison.OrdinalIgnoreCase))
        {
            CloseSheet();
        }

        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => _interop.DisposeAsync();

    public Task FocusTriggerAsync() => _interop.FocusTriggerAsync(_rootElement);
}
