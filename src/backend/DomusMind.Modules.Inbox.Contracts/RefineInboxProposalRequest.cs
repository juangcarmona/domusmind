namespace DomusMind.Modules.Inbox.Contracts;

public sealed record RefineInboxProposalRequest(string Title, string? Description,
    string? Date, string? Time, string? EndDate, string? EndTime, string? DueDate,
    Guid? TargetPlanId = null, int? ReminderMinutesBefore = null,
    Guid? TargetListId = null, Guid? TargetItemId = null, string? Quantity = null);
