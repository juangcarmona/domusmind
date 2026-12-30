namespace DomusMind.Modules.Platform.Contracts;

public sealed record AgendaAssignmentScope(string Version, Guid PairingId, string HouseholdZone,
    string Conversation, IReadOnlyList<string> Recipients, bool CanUseModel, TimeOnly QuietStart, TimeOnly QuietEnd);

public sealed record AgendaAssignmentOffer(Guid Origin, Guid Household, Guid Requester, Guid Pairing,
    string Prompt, string TimeZone, IReadOnlyList<RecurringScheduleRule> Schedule);

public interface IRecurringAgendaAssignments
{
    Task<IReadOnlyList<RecurringAssignmentSlot>?> ProposeAsync(AgendaAssignmentOffer offer, AgendaAssignmentScope scope, CancellationToken ct);
    Task<bool> ConfirmAsync(Guid origin, Guid household, Guid requester, AgendaAssignmentScope scope, CancellationToken ct);
}

public interface IRecurringAgendaPublication
{
    Task<AgendaAssignmentScope?> ReviewScopeAsync(Guid household, Guid requester, CancellationToken ct);
    Task<string?> ReadAsync(Guid household, Guid requester, string scope, DateOnly day, CancellationToken ct);
}
