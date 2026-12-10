using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Taduli.UI.Features.Tasks.Components;

internal sealed class TaskDetailsDrawerInterop(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private const string ModulePath =
        "./_content/Taduli.UI/Features/Tasks/Components/TaskDetailsDrawer.razor.js";

    private IJSObjectReference? _module;
    private ElementReference? _element;

    public async Task InitializeAsync(ElementReference element)
    {
        try
        {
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
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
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
