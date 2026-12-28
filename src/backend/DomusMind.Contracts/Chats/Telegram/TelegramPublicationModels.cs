namespace DomusMind.Contracts.Chats.Telegram;

public sealed record TelegramPublicationRequest(string Name, Guid GrantId, bool AllSharedResources,
    IReadOnlyList<Guid> ResourceIds, string TimeZone, string AtLocal, string QuietStart, string QuietEnd,
    long ExpectedRevision = 0);
public sealed record EnableTelegramPublicationRequest(long ExpectedRevision, string DisclosureRevision,
    bool AcknowledgeExternalProcessing);
public sealed record TelegramPublicationModel(Guid Id, string Name, string Producer, Guid GrantId,
    bool AllSharedResources, IReadOnlyList<Guid> ResourceIds, string TimeZone, string AtLocal,
    string QuietStart, string QuietEnd, string State, string? Reason, long Revision,
    DateTime? NextAtUtc, string? LastState, string? LastReason, DateTime? LastAtUtc, bool IsSharedAgendaSchedule = false);
public sealed record TelegramPublicationsResponse(bool CanManage, IReadOnlyList<TelegramPublicationModel> Jobs);

public sealed record TelegramPublicationRevisionRequest(long ExpectedRevision);
