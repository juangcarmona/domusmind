namespace DomusMind.Modules.Lists.Contracts;

public sealed record ListItemDetail(
    Guid ItemId,
    string Name,
    bool Checked,
    string? Quantity,
    string? Note,
    int Order,
    bool Importance,
    DateOnly? DueDate,
    DateTimeOffset? Reminder,
    string? Repeat,
    Guid? ItemAreaId = null,
    Guid? TargetMemberId = null,
    Guid? CreatedByMemberId = null);

public sealed record GetListDetailResponse(
    Guid ListId,
    string Name,
    string Kind,
    string? Color,
    Guid? AreaId,
    Guid? LinkedPlanId,
    string? LinkedPlanDisplayName,
    int UncheckedCount,
    IReadOnlyList<ListItemDetail> Items,
    string? LinkedEntityType = null,
    Guid? LinkedEntityId = null,
    DateOnly? LinkedMealPlanWeekStart = null,
    bool IsArchived = false,
    Guid? CreatedByMemberId = null,
    bool IsPrivate = false);
