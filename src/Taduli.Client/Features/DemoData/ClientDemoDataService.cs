using System.Net.Http.Json;
using System.Text.Json;
using Taduli.SharedKernel.DemoData;

namespace Taduli.Client.Features.DemoData;

internal sealed class ClientDemoDataService(HttpClient httpClient) : IDemoDataService
{
    public async Task<IReadOnlyList<DemoDataItem>> GetItemsAsync(CancellationToken cancellationToken = default)
    {
        return await httpClient.GetFromJsonAsync<DemoDataItem[]>(DemoDataApi.ItemsPath, cancellationToken)
            ?? throw new JsonException("The demo data endpoint returned no payload.");
    }
}
