using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Taduli.UI.Features.AppShell.Components;

internal sealed class AccountMenuInterop(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private const string ModulePath =
        "./_content/Taduli.UI/Features/AppShell/Components/AccountMenu.razor.js";

    private readonly SemaphoreSlim _lifecycleLock = new(1, 1);
    private bool _isDisposed;
    private bool _isInitialized;
    private IJSObjectReference? _module;
    private ElementReference? _rootElement;

    public async Task InitializeAsync(ElementReference rootElement)
    {
        await _lifecycleLock.WaitAsync(CancellationToken.None);
        try
        {
            if (_isDisposed || _isInitialized)
            {
                return;
            }

            _rootElement = rootElement;
            var module = await GetModuleAsync();
            await module.InvokeVoidAsync(
                "initialize",
                CancellationToken.None,
                rootElement);
            _isInitialized = true;
        }
        catch (JSDisconnectedException)
        {
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    public async Task<string?> GetPreferenceAsync()
    {
        await _lifecycleLock.WaitAsync(CancellationToken.None);
        try
        {
            if (_isDisposed)
            {
                return null;
            }

            try
            {
                return await jsRuntime.InvokeAsync<string>(
                    "TaduliTheme.getPreference",
                    CancellationToken.None);
            }
            catch (JSDisconnectedException)
            {
                return null;
            }
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    public async Task SetPreferenceAsync(string preference)
    {
        await _lifecycleLock.WaitAsync(CancellationToken.None);
        try
        {
            if (_isDisposed)
            {
                return;
            }

            try
            {
                await jsRuntime.InvokeVoidAsync(
                    "TaduliTheme.setPreference",
                    CancellationToken.None,
                    preference);
            }
            catch (JSDisconnectedException)
            {
            }
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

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

    public async ValueTask DisposeAsync()
    {
        await _lifecycleLock.WaitAsync(CancellationToken.None);
        try
        {
            _isDisposed = true;
            if (_module is not null && _rootElement is ElementReference rootElement)
            {
                try
                {
                    await _module.InvokeVoidAsync(
                        "dispose",
                        CancellationToken.None,
                        rootElement);
                    await _module.DisposeAsync();
                }
                catch (JSDisconnectedException)
                {
                }
            }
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
