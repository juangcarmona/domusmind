namespace DomusMind.Application.Abstractions.Integrations.Telegram;

public sealed record TelegramStreamEvidence(bool IsContinuous, long Epoch);

public interface ITelegramStreamEvidence
{
    Task<TelegramStreamEvidence> ReadAsync(long botId, CancellationToken ct);
}
