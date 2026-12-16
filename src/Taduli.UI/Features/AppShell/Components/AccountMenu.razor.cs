using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Taduli.UI.Features.AppShell.Components;

public sealed partial class AccountMenu(
    NavigationManager navigationManager,
    IJSRuntime jsRuntime) : IAsyncDisposable
{
    private readonly AccountMenuInterop _interop = new(jsRuntime);
    private ElementReference _rootElement;
    private bool _isOpen;
    private AccountThemePreference _preference = AccountThemePreference.System;
    private bool _restoreFocusAfterClose = true;
    private bool _wasOpen;

    [Parameter]
    [EditorRequired]
    public string UserName { get; set; } = "Account";

    [Parameter]
    [EditorRequired]
    public string UserEmail { get; set; } = string.Empty;

    private string CurrentReturnUrl
    {
        get
        {
            var relativePath = navigationManager.ToBaseRelativePath(
                navigationManager.Uri);
            return string.IsNullOrWhiteSpace(relativePath)
                ? "/"
                : $"/{relativePath}";
        }
    }

    protected override void OnInitialized()
    {
        navigationManager.LocationChanged += HandleLocationChanged;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            var storedPreference = AccountThemePreferenceExtensions.Parse(
                await _interop.GetPreferenceAsync());
            if (storedPreference != _preference)
            {
                _preference = storedPreference;
                StateHasChanged();
            }
        }

        if (_isOpen == _wasOpen)
        {
            return;
        }

        _wasOpen = _isOpen;
        await _interop.SyncAsync(
            _rootElement,
            _isOpen,
            _restoreFocusAfterClose);
    }

    private async Task ToggleMenuAsync()
    {
        if (!_isOpen)
        {
            await _interop.InitializeAsync(_rootElement);
        }

        _restoreFocusAfterClose = true;
        _isOpen = !_isOpen;
    }

    private void CloseMenu()
    {
        _restoreFocusAfterClose = true;
        _isOpen = false;
    }

    private void CloseMenuForNavigation()
    {
        _restoreFocusAfterClose = false;
        _isOpen = false;
    }

    private void HandleLocationChanged(
        object? sender,
        LocationChangedEventArgs eventArgs)
    {
        if (!_isOpen)
        {
            return;
        }

        _restoreFocusAfterClose = false;
        _isOpen = false;
        StateHasChanged();
    }

    private string GetThemeButtonClass(AccountThemePreference preference) =>
        IsThemeSelected(preference)
            ? "account-theme-choice is-selected"
            : "account-theme-choice";

    private bool IsThemeSelected(AccountThemePreference preference) =>
        _preference == preference;

    private Task SelectThemeAsync(AccountThemePreference preference)
    {
        if (_preference == preference)
        {
            return Task.CompletedTask;
        }

        _preference = preference;
        return _interop.SetPreferenceAsync(preference.ToStorageValue());
    }

    private Task HandleKeyDownAsync(KeyboardEventArgs args)
    {
        if (string.Equals(args.Key, "Escape", StringComparison.Ordinal))
        {
            CloseMenu();
        }

        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        navigationManager.LocationChanged -= HandleLocationChanged;
        await _interop.DisposeAsync();
    }
}
