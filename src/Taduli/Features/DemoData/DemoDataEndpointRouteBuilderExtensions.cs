using Microsoft.AspNetCore.Http.HttpResults;
using Taduli.SharedKernel.DemoData;

namespace Taduli.Features.DemoData;

internal static class DemoDataEndpointRouteBuilderExtensions
{
    public static void MapDemoDataEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapGet(DemoDataApi.ItemsEndpoint, GetItemsAsync)
            .WithName("GetDemoDataItems");
    }

    private static async Task<Ok<IReadOnlyList<DemoDataItem>>> GetItemsAsync(
        IDemoDataService demoDataService,
        CancellationToken cancellationToken)
    {
        var items = await demoDataService.GetItemsAsync(cancellationToken);
        return TypedResults.Ok(items);
    }
}
