using Microsoft.AspNetCore.Components;

namespace Taduli.UI.Features.Tasks.Components;

public sealed partial class SuggestionList
{
    [Parameter]
    [EditorRequired]
    public IReadOnlyList<TaskListItem> Items { get; set; } = [];

    [Parameter]
    public EventCallback<int> OnAdd { get; set; }

    private Task AddAsync(int taskId) => OnAdd.InvokeAsync(taskId);
}
