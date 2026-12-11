using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Taduli.UI.Features.Lists.Components;

public sealed partial class ListNameDialog(
    ListCatalog listCatalog,
    IJSRuntime jsRuntime) : IAsyncDisposable
{
    private readonly ListDialogInterop _interop = new(jsRuntime);
    private DotNetObjectReference<ListNameDialog>? _dotNetReference;
    private ElementReference _dialogScope;
    private FluentDialog? _dialog;
    private string? _error;
    private bool _initialized;
    private string _name = string.Empty;

    [Parameter]
    public ListNameDialogMode Mode { get; set; }

    [Parameter]
    public ListSummary? List { get; set; }

    [Parameter]
    public EventCallback<ListSummary> OnCompleted { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    private bool HasError => _error is not null;

    private string Title =>
        Mode is ListNameDialogMode.Create
            ? "Create a list"
            : $"Rename {List?.Name}";

    private string Description =>
        Mode is ListNameDialogMode.Create
            ? "Keep related tasks together in a list."
            : "Tasks in this list won't change.";

    private string PrimaryActionLabel =>
        Mode is ListNameDialogMode.Create ? "Create list" : "Save name";

    private string? ErrorDescriptionId =>
        HasError ? "list-name-error" : null;

    protected override void OnParametersSet()
    {
        if (_initialized)
        {
            return;
        }

        _name = Mode is ListNameDialogMode.Rename
            ? List?.Name ?? string.Empty
            : string.Empty;
        _initialized = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        _dotNetReference = DotNetObjectReference.Create(this);
        await _interop.InitializeAsync(_dialogScope, _dotNetReference);
        if (_dialog is not null)
        {
            await _dialog.ShowAsync();
        }
    }

    private async Task SaveAsync()
    {
        var result = Mode is ListNameDialogMode.Create
            ? listCatalog.Create(_name)
            : List is null
                ? ListMutationResult.Failure("This list no longer exists.")
                : listCatalog.Rename(List.Id, _name);

        if (!result.Succeeded)
        {
            _error = result.Error;
            return;
        }

        if (result.List is not { } list)
        {
            _error = result.Error;
            return;
        }

        await HideAsync();
        await OnCompleted.InvokeAsync(list);
    }

    private async Task CancelAsync()
    {
        await OnCancel.InvokeAsync();
        if (_dialog is not null)
        {
            await _dialog.HideAsync();
        }
    }

    private async Task HandleInputKeyDownAsync(KeyboardEventArgs args)
    {
        if (args.IsComposing)
        {
            return;
        }

        if (args.Key.Equals("Enter", StringComparison.OrdinalIgnoreCase))
        {
            await SaveAsync();
        }
    }

    [JSInvokable]
    public Task CancelFromEscapeAsync() => CancelAsync();

    private void ClearError() => _error = null;

    private async Task HideAsync()
    {
        if (_dialog is not null)
        {
            await _dialog.HideAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _interop.DisposeAsync();
        _dotNetReference?.Dispose();
    }
}
