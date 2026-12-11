using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Taduli.UI.Features.Tasks.Components;

internal sealed class InlineTaskEntryInterop(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private const string ModulePath =
        "./_content/Taduli.UI/Features/Tasks/Components/InlineTaskEntry.razor.js";

    private const string SyncMethod = "sync";
    private const string DisposeMethod = "dispose";

    private readonly SemaphoreSlim _lifecycleLock = new(1, 1);
    private bool _isDisposed;
    private IJSObjectReference? _module;
    private ElementReference? _element;

    public async Task SyncAsync(
        ElementReference element,
        DotNetObjectReference<InlineTaskEntry> dotNetReference,
        bool isEditing,
        bool focusRetry)
    {
        await _lifecycleLock.WaitAsync(CancellationToken.None);
        try
        {
            if (_isDisposed)
            {
                return;
            }

            _element = element;
            var module = await GetModuleAsync();
            await module.InvokeVoidAsync(
                SyncMethod,
                CancellationToken.None,
                element,
                dotNetReference,
                isEditing,
                focusRetry);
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
            if (_module is not null)
            {
                if (_element is ElementReference element)
                {
                    await _module.InvokeVoidAsync(
                        DisposeMethod,
                        CancellationToken.None,
                        element);
                }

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
