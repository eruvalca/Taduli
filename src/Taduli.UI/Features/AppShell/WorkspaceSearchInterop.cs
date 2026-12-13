using Microsoft.JSInterop;

namespace Taduli.UI.Features.AppShell;

internal sealed class WorkspaceSearchInterop(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private const string ModulePath =
        "./_content/Taduli.UI/Features/AppShell/WorkspaceSearch.razor.js";

    private IJSObjectReference? _module;
    private bool _isDisposed;

    public async Task<string> GetQueryAsync()
    {
        if (_isDisposed)
        {
            return string.Empty;
        }

        try
        {
            var module = await GetModuleAsync();
            return await module.InvokeAsync<string>(
                "getQuery",
                CancellationToken.None);
        }
        catch (JSDisconnectedException)
        {
            return string.Empty;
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
