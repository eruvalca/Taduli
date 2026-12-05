namespace Taduli.SharedKernel.DemoData;

public interface IDemoDataService
{
    Task<IReadOnlyList<DemoDataItem>> GetItemsAsync(CancellationToken cancellationToken = default);
}
