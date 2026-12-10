using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Taduli.UI.Features.Tasks.Components;

public sealed partial class InlineTaskEntry
{
    private bool HasValidated { get; set; }

    private bool WasEditing { get; set; }

    private bool IsClosing { get; set; }

    private bool IgnoreNextFocusOut { get; set; }

    [Parameter]
    public bool IsEditing { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    [Parameter]
    public string? SaveError { get; set; }

    [Parameter]
    public bool ShowSuccess { get; set; }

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

    protected override void OnParametersSet()
    {
        if (IsEditing && !WasEditing)
        {
            Title = string.Empty;
            HasValidated = false;
            IsClosing = false;
            IgnoreNextFocusOut = false;
        }

        WasEditing = IsEditing;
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
        if (IsSaving)
        {
            return;
        }

        if (string.Equals(args.Key, "Tab", StringComparison.Ordinal) && !args.ShiftKey)
        {
            IgnoreNextFocusOut = true;
        }
        else if (string.Equals(args.Key, "Enter", StringComparison.Ordinal))
        {
            await SaveAsync();
        }
    }

    private void HandleCancelKeyDown(KeyboardEventArgs args)
    {
        if (string.Equals(args.Key, "Tab", StringComparison.Ordinal) && args.ShiftKey)
        {
            IgnoreNextFocusOut = true;
        }
    }

    private async Task HandleEditorKeyDownAsync(KeyboardEventArgs args)
    {
        if (IsSaving
            || !string.Equals(args.Key, "Escape", StringComparison.Ordinal))
        {
            return;
        }

        IsClosing = true;
        WasEditing = false;
        await OnCancel.InvokeAsync();
    }

    private Task HandleBlurAsync()
    {
        if (IgnoreNextFocusOut)
        {
            IgnoreNextFocusOut = false;
            return Task.CompletedTask;
        }

        return SaveAsync();
    }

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
}
