using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Taduli.UI.Features.Tasks.Components;

public sealed partial class InlineTaskEntry(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private readonly InlineTaskEntryInterop _interop = new(jsRuntime);
    private DotNetObjectReference<InlineTaskEntry>? _dotNetReference;
    private ElementReference _rootElement;
    private string? _previousSaveError;

    private bool HasValidated { get; set; }

    private bool WasEditing { get; set; }

    private bool IsClosing { get; set; }

    [Parameter]
    public bool IsEditing { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    [Parameter]
    public string? SaveError { get; set; }

    [Parameter]
    public bool ShowSuccess { get; set; }

    [Parameter]
    public string DestinationListName { get; set; } = "Tasks";

    [Parameter]
    public bool AddsToMyDay { get; set; }

    [Parameter]
    public EventCallback OnStart { get; set; }

    [Parameter]
    public EventCallback<string> OnSave { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    private string Title { get; set; } = string.Empty;

    private bool HasValidationError =>
        HasValidated && string.IsNullOrWhiteSpace(Title);

    private string? AriaInvalid => HasValidationError ? "true" : null;

    private string? DescriptionId =>
        HasValidationError ? "quick-add-title-message" : null;

    private string EditorRowClass =>
        HasValidationError || SaveError is not null
            ? "inline-task-entry__row is-error"
            : "inline-task-entry__row";

    private static string SaveGuidance =>
        OperatingSystem.IsBrowser()
            ? "Tap Return or outside to save."
            : "Press Enter or click outside to save. Press Esc to cancel.";

    private string SavingDescription =>
        AddsToMyDay
            ? $"This task will appear in {DestinationListName} and My Day after it saves."
            : $"This task will appear in {DestinationListName} after it saves.";

    private string DestinationDescription =>
        AddsToMyDay
            ? $"Saves to {DestinationListName} and adds to My Day."
            : $"Saves to {DestinationListName}.";

    private string SuccessDescription =>
        AddsToMyDay
            ? $"Added to {DestinationListName} and My Day."
            : $"Added to {DestinationListName}.";

    protected override void OnParametersSet()
    {
        if (IsEditing && !WasEditing)
        {
            Title = string.Empty;
            HasValidated = false;
            IsClosing = false;
        }

        WasEditing = IsEditing;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var focusRetry = SaveError is not null
            && !string.Equals(
                SaveError,
                _previousSaveError,
                StringComparison.Ordinal);
        _previousSaveError = SaveError;
        _dotNetReference ??= DotNetObjectReference.Create(this);
        await _interop.SyncAsync(
            _rootElement,
            _dotNetReference,
            IsEditing,
            focusRetry);
    }

    private Task StartAsync() => OnStart.InvokeAsync();

    private async Task CancelAsync()
    {
        IsClosing = true;
        WasEditing = false;
        await OnCancel.InvokeAsync();
    }

    private async Task HandleKeyDownAsync(KeyboardEventArgs args)
    {
        if (IsSaving || args.IsComposing)
        {
            return;
        }

        if (string.Equals(args.Key, "Enter", StringComparison.Ordinal))
        {
            await SaveAsync();
        }
    }

    private async Task HandleEditorKeyDownAsync(KeyboardEventArgs args)
    {
        if (IsSaving
            || args.IsComposing
            || !string.Equals(args.Key, "Escape", StringComparison.Ordinal))
        {
            return;
        }

        IsClosing = true;
        WasEditing = false;
        await OnCancel.InvokeAsync();
    }

    [JSInvokable]
    public Task NotifyPointerOutsideAsync() =>
        InvokeAsync(async () =>
        {
            await SaveAsync();
            StateHasChanged();
        });

    private Task RetryAsync() => SaveAsync();

    private async Task SaveAsync()
    {
        if (!IsEditing || IsSaving || IsClosing)
        {
            return;
        }

        var title = Title.Trim();
        if (title.Length is 0)
        {
            HasValidated = true;
            return;
        }

        HasValidated = false;
        await OnSave.InvokeAsync(title);
    }

    private void ClearValidation() => HasValidated = false;

    public async ValueTask DisposeAsync()
    {
        await _interop.DisposeAsync();
        _dotNetReference?.Dispose();
    }
}
