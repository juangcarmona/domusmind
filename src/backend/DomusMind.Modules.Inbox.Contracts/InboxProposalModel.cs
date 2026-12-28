namespace DomusMind.Modules.Inbox.Contracts;

public sealed record InboxProposalModel(Guid ProposalId, string Type, string Title, string? Description,
    string? Date, string? Time, string? EndDate, string? EndTime, string? DueDate,
    string Status, string? UnresolvedDetails, Guid? ResultId, string? TargetPlanTitle,
    Guid? TargetPlanId, int? ReminderMinutesBefore, Guid? TargetListId = null,
    Guid? TargetItemId = null, string? Quantity = null);
