namespace DomusMind.Modules.Calendar.Contracts;

public sealed record CreateCalendarSubscriptionResponse(Guid Id, string Label, Guid? MemberId,
    DateTime ExpiresAtUtc, string Url);
