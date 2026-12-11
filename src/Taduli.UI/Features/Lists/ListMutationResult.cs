namespace Taduli.UI.Features.Lists;

public sealed record class ListMutationResult(ListSummary? List, string? Error)
{
    public bool Succeeded => List is not null;

    public static ListMutationResult Failure(string error) =>
        new(List: null, Error: error);

    public static ListMutationResult Success(ListSummary list) =>
        new(List: list, Error: null);
}
