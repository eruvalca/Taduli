using Microsoft.JSInterop;

namespace Taduli.UI.Features.Tasks.Components;

internal sealed class TaskWorkspaceViewInterop(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private const string ModulePath =
        "./_content/Taduli.UI/Features/Tasks/Components/TaskWorkspaceView.razor.js";

    private IJSObjectReference? _module;
    private bool _isDisposed;

    public async Task<string> GetSearchQueryAsync()
    {
        if (_isDisposed)
        {
            return string.Empty;
        }

        try
        {
            var module = await GetModuleAsync();
            return await module.InvokeAsync<string>(
                "getSearchQuery",
                CancellationToken.None);
        }
        catch (JSDisconnectedException)
        {
            return string.Empty;
        }
    }

    public async Task FocusSearchAsync()
    {
        if (_isDisposed)
        {
            return;
        }

        try
        {
            var module = await GetModuleAsync();
            await module.InvokeVoidAsync(
                "focusSearch",
                CancellationToken.None);
        }
        catch (JSDisconnectedException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        _isDisposed = true;
        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }
        }
    }

    private async Task<IJSObjectReference> GetModuleAsync()
    {
        try
        {
            return _module ??= await jsRuntime.InvokeAsync<IJSObjectReference>(
                "import",
                CancellationToken.None,
                ModulePath);
        }
        catch (JSDisconnectedException)
        {
            throw;
        }
    }
}
