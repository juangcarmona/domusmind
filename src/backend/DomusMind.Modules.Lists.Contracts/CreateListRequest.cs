namespace DomusMind.Modules.Lists.Contracts;

public sealed record CreateListRequest(
    Guid FamilyId,
    string Name,
    string? Kind,
    Guid? AreaId,
    Guid? LinkedPlanId,
    bool IsPrivate = false);
