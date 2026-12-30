namespace DomusMind.Application.Abstractions.Integrations.Telegram;

// A candidate is a UI hint, never a pairing, identity proof or disclosure grant.
public interface ITelegramSetupHints
{
    /// <summary>The group that the operator configured, if any.</summary>
    string? SuggestedChatId { get; }

    /// <summary>The last group where the bot saw somebody join, itself included. It is a hint for a manager and grants nothing.</summary>
    long? RecentGroup { get; }

    void ObserveGroup(long chatId);
}
