namespace DomusMind.Contracts.Chats.Telegram;

public sealed record CreateTelegramReadGrantRequest(IReadOnlyList<string> Capabilities,
    bool AllSharedResources, IReadOnlyList<Guid> ResourceIds, string ReadTimeZone, int ExpiryDays,
    bool AllowInference, string DisclosureRevision, bool AcknowledgeExternalProcessing, string? HerdDisclosureRevision = null);
public sealed record TelegramProviderDisclosure(Guid Id, string Name, string Hosting, string Model);
public sealed record TelegramReadDisclosures(string Revision, string Explanation,
    IReadOnlyList<TelegramProviderDisclosure> Providers, string? InboxCaptureUrl, string? HerdDisclosureRevision = null);
public sealed record TelegramReadGrantModel(Guid Id, IReadOnlyList<string> Capabilities, bool AllSharedResources,
    IReadOnlyList<Guid> ResourceIds, string ReadTimeZone, bool AllowInference, DateTime ExpiresAtUtc,
    bool IsCurrent, string? Reason, bool AllowsHerd = false);
public sealed record TelegramReadSettings(bool CanManage, TelegramReadDisclosures Disclosures, TelegramReadGrantModel? Grant);
