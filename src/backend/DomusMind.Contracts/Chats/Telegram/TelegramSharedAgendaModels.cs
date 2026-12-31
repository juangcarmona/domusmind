namespace DomusMind.Contracts.Chats.Telegram;

public sealed record TelegramSharedAgendaSettings(string? TimeZone, long? GrantRevision, bool ConsentCurrent, long? JobRevision, string? AtLocal,
    bool Publishing, DateTime? NextAtUtc, string? LastState, string? LastReason, bool CanRetry);

public sealed record RetryTelegramSummaryRequest(long ExpectedJobRevision);

public sealed record SaveTelegramSharedAgendaRequest(Guid PairingId, long PairingGeneration,
    long? ExpectedGrantRevision, long? ExpectedJobRevision, string DisclosureRevision, bool Publish, string AtLocal, string? ExpectedTimeZone = null);
