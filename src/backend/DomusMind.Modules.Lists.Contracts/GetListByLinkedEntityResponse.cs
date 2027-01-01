namespace DomusMind.Modules.Lists.Contracts;

/// <summary>
/// Returns null when no linked list is found (HTTP 404 at controller level).
/// </summary>
public sealed record GetListByLinkedEntityResponse(
    Guid ListId,
    string Name,
    string Kind,
    int ItemCount,
    int UncheckedCount,
    IReadOnlyList<LinkedListSummary>? AdditionalLists = null);

public sealed record LinkedListSummary(Guid ListId, string Name, string Kind, int ItemCount, int UncheckedCount);
