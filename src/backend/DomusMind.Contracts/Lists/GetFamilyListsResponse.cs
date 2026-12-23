namespace DomusMind.Contracts.Lists;

public sealed record ListSummary(
    Guid Id,
    string Name,
    string Kind,
    Guid? AreaId,
    Guid? LinkedPlanId,
    int UncheckedCount,
    int ItemCount = 0,
    string? LinkedEntityType = null,
    Guid? LinkedEntityId = null);

public sealed record GetFamilyListsResponse(
    IReadOnlyList<ListSummary> Lists);
