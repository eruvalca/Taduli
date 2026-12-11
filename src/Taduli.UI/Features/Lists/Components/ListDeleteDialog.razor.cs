using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Taduli.UI.Features.Lists.Components;

public sealed partial class ListDeleteDialog(
    ListCatalog listCatalog,
    IJSRuntime jsRuntime) : IAsyncDisposable
{
    private readonly ListDialogInterop _interop = new(jsRuntime);
    private DotNetObjectReference<ListDeleteDialog>? _dotNetReference;
    private ElementReference _dialogScope;
    private FluentDialog? _dialog;
    private string? _error;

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
    public EventCallback<ListSummary> OnCompleted { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    private string ConfirmationMessage
    {
        get
        {
            if (List.TaskCount is 0)
            {
                return "This empty list will be deleted.";
            }

            var destination = listCatalog.GetDeletionDestination(List.Id);
            if (destination is null)
            {
                return "This is your last list, so it cannot be deleted.";
            }

            var taskLabel = List.TaskCount is 1 ? "task" : "tasks";
            var taskCount = List.TaskCount.ToString(CultureInfo.InvariantCulture);
            return $"{List.Name} will be deleted. Its {taskCount} {taskLabel} will move to {destination.Name}.";
        }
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

    private async Task DeleteAsync()
    {
        if (!listCatalog.Delete(List.Id))
        {
            _error = "This is your last list, so it cannot be deleted.";
            return;
        }

        await HideAsync();
        await OnCompleted.InvokeAsync(List);
    }

    private async Task CancelAsync()
    {
        await OnCancel.InvokeAsync();
        if (_dialog is not null)
        {
            await _dialog.HideAsync();
        }
    }

    [JSInvokable]
    public Task CancelFromEscapeAsync() => CancelAsync();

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
