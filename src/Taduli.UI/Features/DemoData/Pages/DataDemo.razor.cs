using System.Net.Http;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Taduli.SharedKernel.DemoData;

namespace Taduli.UI.Features.DemoData.Pages;

public sealed partial class DataDemo(IDemoDataService demoDataService, ILogger<DataDemo> logger) : IAsyncDisposable
{
    private readonly CancellationTokenSource _loadCancellationTokenSource = new();
    private string? _loadError;

    [PersistentState]
    public IReadOnlyList<DemoDataItem>? Items { get; set; }

    protected override async Task OnInitializedAsync()
    {
        if (Items is null)
        {
            await LoadItemsAsync();
        }
    }

    private async Task LoadItemsAsync()
    {
        _loadError = null;

        try
        {
            Items = await demoDataService.GetItemsAsync(_loadCancellationTokenSource.Token);
        }
        catch (HttpRequestException exception) when (!_loadCancellationTokenSource.IsCancellationRequested)
        {
            LogLoadFailed(logger, exception);
            _loadError = "Unable to load the demo data. Please try again.";
        }
        catch (JsonException exception) when (!_loadCancellationTokenSource.IsCancellationRequested)
        {
            LogLoadFailed(logger, exception);
            _loadError = "The demo data response could not be read. Please try again.";
        }
        catch (OperationCanceledException exception) when (!_loadCancellationTokenSource.IsCancellationRequested)
        {
            LogLoadFailed(logger, exception);
            _loadError = "Loading the demo data timed out. Please try again.";
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _loadCancellationTokenSource.CancelAsync();
        _loadCancellationTokenSource.Dispose();
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to load the demo data.")]
    private static partial void LogLoadFailed(ILogger logger, Exception exception);
}
