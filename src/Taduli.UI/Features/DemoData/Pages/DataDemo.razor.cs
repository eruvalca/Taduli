using System.Net.Http;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Taduli.SharedKernel.DemoData;

namespace Taduli.UI.Features.DemoData.Pages;

public sealed partial class DataDemo(IDemoDataService demoDataService, ILogger<DataDemo> logger) : IAsyncDisposable
{
    private readonly CancellationTokenSource _loadCancellationTokenSource = new();
    private DemoDataLoadState _loadState = new DemoDataLoading();

    [PersistentState]
    public IReadOnlyList<DemoDataItem>? Items { get; set; }

    protected override async Task OnInitializedAsync()
    {
        if (Items is null)
        {
            await LoadItemsAsync();
        }
        else
        {
            _loadState = new DemoDataLoaded(Items);
        }
    }

    private async Task LoadItemsAsync()
    {
        _loadState = new DemoDataLoading();

        try
        {
            Items = await demoDataService.GetItemsAsync(_loadCancellationTokenSource.Token);
            _loadState = new DemoDataLoaded(Items);
        }
        catch (HttpRequestException exception) when (!_loadCancellationTokenSource.IsCancellationRequested)
        {
            LogLoadFailed(logger, exception);
            _loadState = new DemoDataLoadFailed("Unable to load the demo data. Please try again.");
        }
        catch (JsonException exception) when (!_loadCancellationTokenSource.IsCancellationRequested)
        {
            LogLoadFailed(logger, exception);
            _loadState = new DemoDataLoadFailed("The demo data response could not be read. Please try again.");
        }
        catch (OperationCanceledException exception) when (!_loadCancellationTokenSource.IsCancellationRequested)
        {
            LogLoadFailed(logger, exception);
            _loadState = new DemoDataLoadFailed("Loading the demo data timed out. Please try again.");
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

    private sealed record class DemoDataLoading;
    private sealed record class DemoDataLoaded(IReadOnlyList<DemoDataItem> Items);
    private sealed record class DemoDataLoadFailed(string Message);
    private readonly union DemoDataLoadState(DemoDataLoading, DemoDataLoaded, DemoDataLoadFailed);
}
