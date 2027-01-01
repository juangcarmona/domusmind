namespace DomusMind.Modules.Lists.Contracts;

/// <summary>Everything that a product had when it was removed, so that it can be put back as it was.</summary>
public sealed record RemovedListItem(Guid Id, string Name, string? Quantity, string? Note, int Order, bool Checked,
    bool Importance, DateOnly? DueDate, DateTimeOffset? Reminder, string? Repeat, DateOnly? RepeatSetOn, Guid? AreaId, Guid? TargetMemberId, Guid? CreatedByMemberId = null);
