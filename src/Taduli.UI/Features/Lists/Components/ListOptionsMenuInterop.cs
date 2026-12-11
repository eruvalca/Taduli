using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Taduli.UI.Features.Lists.Components;

internal sealed class ListOptionsMenuInterop(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private const string ModulePath =
        "./_content/Taduli.UI/Features/Lists/Components/ListOptionsMenu.razor.js";

    private readonly SemaphoreSlim _lifecycleLock = new(1, 1);
    private bool _isDisposed;
    private IJSObjectReference? _module;
    private ElementReference? _rootElement;

    public async Task SyncAsync(
        ElementReference rootElement,
        bool isOpen,
        bool restoreFocus)
    {
        await _lifecycleLock.WaitAsync(CancellationToken.None);
        try
        {
            if (_isDisposed)
            {
                return;
            }

            _rootElement = rootElement;
            var module = await GetModuleAsync();
            await module.InvokeVoidAsync(
                "sync",
                CancellationToken.None,
                rootElement,
                isOpen,
                restoreFocus);
        }
        catch (JSDisconnectedException)
        {
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    public async Task FocusTriggerAsync(ElementReference rootElement)
    {
        await _lifecycleLock.WaitAsync(CancellationToken.None);
        try
        {
            if (_isDisposed)
            {
                return;
            }

            var module = await GetModuleAsync();
            await module.InvokeVoidAsync(
                "focusTrigger",
                CancellationToken.None,
                rootElement);
        }
        catch (JSDisconnectedException)
        {
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _lifecycleLock.WaitAsync(CancellationToken.None);
        try
        {
            _isDisposed = true;
            if (_module is not null && _rootElement is ElementReference rootElement)
            {
                await _module.InvokeVoidAsync(
                    "dispose",
                    CancellationToken.None,
                    rootElement);
                await _module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
        }
        finally
        {
            _lifecycleLock.Release();
            _lifecycleLock.Dispose();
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
