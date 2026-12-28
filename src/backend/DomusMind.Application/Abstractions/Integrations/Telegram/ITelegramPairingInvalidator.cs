namespace DomusMind.Application.Abstractions.Integrations.Telegram;

// Atomic generation fencing belongs to persistence, not to the Telegram HTTP adapter.
public interface ITelegramPairingInvalidator
{
    Task PauseAsync(Guid pairingId, string reason, CancellationToken ct);
}
