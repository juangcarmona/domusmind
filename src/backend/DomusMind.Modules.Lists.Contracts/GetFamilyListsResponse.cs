namespace DomusMind.Modules.Lists.Contracts;

public sealed record ListSummary(
    Guid Id,
    string Name,
    string Kind,
    Guid? AreaId,
    Guid? LinkedPlanId,
    int UncheckedCount,
    int ItemCount = 0,
    string? LinkedEntityType = null,
    Guid? LinkedEntityId = null,
    Guid? CreatedByMemberId = null,
    bool IsPrivate = false);

public sealed record GetFamilyListsResponse(
    IReadOnlyList<ListSummary> Lists);
