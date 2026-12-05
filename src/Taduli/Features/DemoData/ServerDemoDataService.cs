using System.Collections.ObjectModel;
using Taduli.SharedKernel.DemoData;

namespace Taduli.Features.DemoData;

internal sealed class ServerDemoDataService : IDemoDataService
{
    private static readonly ReadOnlyCollection<DemoDataItem> _items = new([
        new(1, "Shared contract", "The model and service interface come from Taduli.SharedKernel."),
        new(2, "Server implementation", "Static and Interactive Server rendering use direct server-side data access."),
        new(3, "Client implementation", "Interactive WebAssembly rendering calls this feature's minimal API."),
    ]);

    public Task<IReadOnlyList<DemoDataItem>> GetItemsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<DemoDataItem>>(_items);
    }
}
