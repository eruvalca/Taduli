using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Taduli.UI.Features.Lists.Components;

internal sealed class ListDialogInterop(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private const string ModulePath =
        "./_content/Taduli.UI/Features/Lists/Components/ListNameDialog.razor.js";

    private bool _isDisposed;
    private IJSObjectReference? _module;
    private ElementReference? _scopeElement;

    public async Task InitializeAsync<TComponent>(
        ElementReference scopeElement,
        DotNetObjectReference<TComponent> componentReference)
        where TComponent : class
    {
        if (_isDisposed)
        {
            return;
        }

        _scopeElement = scopeElement;
        try
        {
            var module = await GetModuleAsync();
            await module.InvokeVoidAsync(
                "initialize",
                CancellationToken.None,
                scopeElement,
                componentReference);
        }
        catch (JSDisconnectedException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        _isDisposed = true;
        if (_module is not null && _scopeElement is ElementReference scopeElement)
        {
            try
            {
                await _module.InvokeVoidAsync(
                    "dispose",
                    CancellationToken.None,
                    scopeElement);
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
