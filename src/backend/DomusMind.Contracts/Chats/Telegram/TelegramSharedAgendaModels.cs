namespace DomusMind.Contracts.Chats.Telegram;

public sealed record TelegramSharedAgendaSettings(string? TimeZone, Guid? GrantId, long? GrantRevision,
    bool ConsentCurrent, string? ConsentReason, Guid? JobId, long? JobRevision, string? AtLocal,
    bool Publishing, DateTime? NextAtUtc, string? LastState, string? LastReason, string? ExistingPublicationName,
    TelegramLegacyAgendaPublication? LegacyPublication = null, string? LegacyTransitionBlock = null,
    bool AssistantAllowed = false);

public sealed record SaveTelegramSharedAgendaRequest(Guid PairingId, long PairingGeneration,
    long? ExpectedGrantRevision, long? ExpectedJobRevision, string DisclosureRevision,
    bool ConsentToSharedAgenda, bool Publish, string AtLocal, string? ExpectedTimeZone = null);

/// <summary>Lets the assistant interpret what the group writes, or withdraws it. The approved disclosure names who processes it.</summary>
public sealed record AllowTelegramAssistantRequest(Guid GrantId, long ExpectedGrantRevision, string DisclosureRevision, bool Allow);

public sealed record RevokeTelegramSharedAgendaRequest(Guid GrantId, long ExpectedGrantRevision);


public sealed record TelegramLegacyAgendaPublication(Guid Id, long Revision, string Name, string AtLocal,
    string TimeZone, DateTime? NextAtUtc);

public sealed record ReplaceTelegramAgendaPublicationRequest(Guid PairingId, long PairingGeneration,
    Guid LegacyJobId, long ExpectedLegacyRevision, long? ExpectedGrantRevision, long? ExpectedJobRevision,
    string DisclosureRevision, bool ConsentToSharedAgenda, bool ConfirmReplacement, string AtLocal,
    Guid? ExpectedGrantId, Guid? ExpectedJobId, string? ExpectedTimeZone = null);
