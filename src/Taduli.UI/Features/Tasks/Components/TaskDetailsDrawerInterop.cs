using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Taduli.UI.Features.Tasks.Components;

internal sealed class TaskDetailsDrawerInterop(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private const string ModulePath =
        "./_content/Taduli.UI/Features/Tasks/Components/TaskDetailsDrawer.razor.js";

    private readonly SemaphoreSlim _lifecycleLock = new(1, 1);
    private bool _isDisposed;
    private IJSObjectReference? _module;
    private ElementReference? _element;

    public async Task InitializeAsync(ElementReference element)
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
                "initialize",
                CancellationToken.None,
                element);
        }
        catch (JSDisconnectedException)
        {
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    public async Task FocusCompletionAsync(ElementReference element)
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
                "focusCompletion",
                CancellationToken.None,
                element);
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
            if (_module is not null && _element is ElementReference element)
            {
                await _module.InvokeVoidAsync(
                    "dispose",
                    CancellationToken.None,
                    element);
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
