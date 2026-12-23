namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramOptions
{
    public bool Enabled { get; set; }
    public bool DocumentGroupSearchEnabled { get; set; }
    public bool DocumentImportEnabled { get; set; }
    public bool RecoverVerifiedAudienceAfterRestart { get; set; }
    public string? BotTokenFile { get; set; }
    public string? SuggestedChatId { get; set; }
    public string? ApplicationBaseUrl { get; set; }
}
