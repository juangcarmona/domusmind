namespace DomusMind.Application.Abstractions.Integrations.Telegram;

// A candidate is a UI hint, never a pairing, identity proof or disclosure grant.
public interface ITelegramSetupHints { string? SuggestedChatId { get; } }
