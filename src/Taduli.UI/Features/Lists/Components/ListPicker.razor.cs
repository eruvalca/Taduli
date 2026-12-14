using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Taduli.UI.Features.Lists.Components;

public sealed partial class ListPicker
{
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<ListSummary> Items { get; set; } = [];

    [Parameter]
    public EventCallback OnCreate { get; set; }

    private static string ListAccessibleName(ListSummary item) =>
        $"{item.Name} {ListMetadataLabel(item)}";

    private static string ListMetadataLabel(ListSummary item) =>
        item.IsDefault ? "Default list" : TaskCountLabel(item.OpenTaskCount);

    private static string TaskCountLabel(int count) =>
        count is 1
            ? "1 open task"
            : $"{count.ToString(CultureInfo.InvariantCulture)} open tasks";

    private Task NotifyCreateAsync() => OnCreate.InvokeAsync();
}
