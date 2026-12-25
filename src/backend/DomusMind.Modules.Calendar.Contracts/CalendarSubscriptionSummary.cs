namespace DomusMind.Modules.Calendar.Contracts;

public sealed record CalendarSubscriptionSummary(Guid Id, string Label, Guid? MemberId,
    DateTime CreatedAtUtc, DateTime ExpiresAtUtc, DateTime? RevokedAtUtc,
    DateTime? LastAccessedAtUtc, int AccessCount);
