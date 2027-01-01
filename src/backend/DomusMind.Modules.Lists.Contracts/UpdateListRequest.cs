namespace DomusMind.Modules.Lists.Contracts;

public sealed record UpdateListRequest(
    string? Name,
    Guid? AreaId,
    bool ClearArea,
    Guid? LinkedPlanId,
    bool ClearLinkedPlan,
    string? Kind,
    string? Color,
    bool ClearColor,
    bool? IsPrivate = null);

public sealed record UpdateListResponse(
    Guid ListId,
    string Name,
    string? Color,
    Guid? AreaId,
    Guid? LinkedPlanId,
    string Kind);
