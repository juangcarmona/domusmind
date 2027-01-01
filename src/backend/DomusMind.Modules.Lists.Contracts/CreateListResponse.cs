namespace DomusMind.Modules.Lists.Contracts;

public sealed record CreateListResponse(
    Guid ListId,
    Guid FamilyId,
    string Name,
    string Kind,
    Guid? AreaId,
    Guid? LinkedPlanId,
    DateTime CreatedAtUtc,
    Guid? CreatedByMemberId = null,
    bool IsPrivate = false);
