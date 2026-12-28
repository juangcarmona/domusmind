namespace DomusMind.Modules.Calendar.Contracts;

public sealed record CreateCalendarSubscriptionRequest(Guid FamilyId, string Label, Guid? MemberId);
