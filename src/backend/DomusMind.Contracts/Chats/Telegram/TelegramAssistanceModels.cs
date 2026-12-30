namespace DomusMind.Contracts.Chats.Telegram;

/// <summary>Whether the bot helps in the verified group, and what a manager has to know before allowing it.</summary>
public sealed record TelegramAssistance(bool Allowed, string? Reason, string? TimeZone, string DisclosureRevision,
    IReadOnlyList<TelegramProviderDisclosure> Models);

public sealed record SetTelegramAssistanceRequest(Guid PairingId, long PairingGeneration, string DisclosureRevision, bool Allow);
