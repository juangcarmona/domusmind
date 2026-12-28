namespace DomusMind.Application.Abstractions.Integrations.Telegram;

public sealed record TelegramSendResult(string Outcome, string Reason, long? MessageId = null,
    bool Retryable = false, int? RetryAfterSeconds = null, bool PausePairing = false);
public sealed record TelegramInlineButton(string Text, string? CallbackData = null, string? Url = null);

public interface ITelegramMessages
{
    Task AnswerCallbackAsync(string id, CancellationToken ct);
    Task RemoveButtonsAsync(long chatId, long messageId, CancellationToken ct);
    Task<TelegramSendResult> SendWithButtonsAsync(long chatId, string text, long? replyToMessageId,
        IReadOnlyList<TelegramInlineButton> buttons, CancellationToken ct);
    Task<TelegramSendResult> SendPlainAsync(long chatId, string text, long? replyToMessageId, CancellationToken ct);
}
