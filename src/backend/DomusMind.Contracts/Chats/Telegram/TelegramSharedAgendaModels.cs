namespace DomusMind.Contracts.Chats.Telegram;

public sealed record TelegramSharedAgendaSettings(string? TimeZone, Guid? GrantId, long? GrantRevision,
    bool ConsentCurrent, string? ConsentReason, Guid? JobId, long? JobRevision, string? AtLocal,
    bool Publishing, DateTime? NextAtUtc, string? LastState, string? LastReason, string? ExistingPublicationName);

public sealed record SaveTelegramSharedAgendaRequest(Guid PairingId, long PairingGeneration,
    long? ExpectedGrantRevision, long? ExpectedJobRevision, string DisclosureRevision,
    bool ConsentToSharedAgenda, bool Publish, string AtLocal);

public sealed record RevokeTelegramSharedAgendaRequest(Guid GrantId, long ExpectedGrantRevision);
