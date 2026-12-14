namespace DomusMind.Application.Abstractions.Integrations.Telegram;

public sealed record TelegramSendResult(string Outcome, string Reason, long? MessageId = null,
    bool Retryable = false, int? RetryAfterSeconds = null, bool PausePairing = false);
public interface ITelegramMessages
{
    Task<TelegramSendResult> SendPlainAsync(long chatId, string text, long? replyToMessageId, CancellationToken ct);
}
