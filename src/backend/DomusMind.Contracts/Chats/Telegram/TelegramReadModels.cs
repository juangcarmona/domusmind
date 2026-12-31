namespace DomusMind.Contracts.Chats.Telegram;

public sealed record TelegramProviderDisclosure(string Name, string Hosting, string Model);
public sealed record TelegramReadDisclosures(string Revision, IReadOnlyList<TelegramProviderDisclosure> Providers, string? InboxCaptureUrl);
