namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramOptions
{
    public bool Enabled { get; set; }
    /// <summary>Lets a Development environment reach Telegram. Off by default so a development start never touches a real bot.</summary>
    public bool AllowDevelopmentReceiver { get; set; }
    public bool DocumentGroupSearchEnabled { get; set; }
    public bool DocumentImportEnabled { get; set; }
    public bool RecoverVerifiedAudienceAfterRestart { get; set; } = true;
    /// <summary>Publishes the reminders of Plans in the family group. Turning it off keeps the reminders of the Plans.</summary>
    public bool RemindersEnabled { get; set; } = true;
    public string? BotTokenFile { get; set; }
    public string? SuggestedChatId { get; set; }
    public string? ApplicationBaseUrl { get; set; }
}
