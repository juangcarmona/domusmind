namespace DomusMind.Contracts.Chats.Telegram;

public sealed record TelegramResourceOption(Guid Id, string Label, IReadOnlyList<string> Capabilities);
public sealed record TelegramSetupInfo(string? BotUsername, string? SuggestedChatId,
    bool ReceiverConnected, bool? BotAdministrator, string? Problem,
    IReadOnlyList<TelegramResourceOption> Resources, bool ResourcesTruncated);
