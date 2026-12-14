namespace DomusMind.Infrastructure.Integrations.Telegram;

// One process owns the poll lease and its nonrecoverable transient keys.
public sealed class TelegramProcessIdentity
{
    public Guid Id { get; } = Guid.NewGuid();
}
