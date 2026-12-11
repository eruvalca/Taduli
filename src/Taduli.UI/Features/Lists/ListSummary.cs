namespace Taduli.UI.Features.Lists;

public sealed record class ListSummary(
    Guid Id,
    string Name,
    string RouteName,
    bool IsDefault,
    int TaskCount,
    int OpenTaskCount)
{
    public string Href => $"/lists/{RouteName}";
}
