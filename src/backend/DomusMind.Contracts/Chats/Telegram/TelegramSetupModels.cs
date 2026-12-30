namespace DomusMind.Contracts.Chats.Telegram;

public sealed record TelegramSetupInfo(string? BotUsername, string? SuggestedChatId, string? SuggestedChatTitle,
    bool ReceiverConnected, bool? BotAdministrator, string? Problem);
