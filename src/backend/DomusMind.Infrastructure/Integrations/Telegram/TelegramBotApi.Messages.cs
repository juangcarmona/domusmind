using System.Net;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed partial class TelegramBotApi
{
    public Task<TelegramSendResult> SendPlainAsync(long chatId, string text, long? replyToMessageId, CancellationToken ct) =>
        SendAsync(chatId, text, replyToMessageId, null, ct);

    public Task<TelegramSendResult> SendWithButtonsAsync(long chatId, string text, long? replyToMessageId,
        IReadOnlyList<TelegramInlineButton> buttons, CancellationToken ct) =>
        SendAsync(chatId, text, replyToMessageId, buttons, ct);

    public Task<TelegramSendResult> SendInteractiveAsync(long chatId, string text, long? replyToMessageId,
        IReadOnlyList<TelegramInlineButton>? buttons, IReadOnlyList<TelegramBoldSpan> bold, bool forceReply, CancellationToken ct) =>
        SendAsync(chatId, text, replyToMessageId, buttons, ct, bold, forceReply);

    public Task<TelegramSendResult> SendPrivateTopicAsync(long chatId, long threadId, long replyToMessageId,
        string text, CancellationToken ct) =>
        SendAsync(chatId, text, replyToMessageId, null, ct, threadId: threadId);

    public Task AnswerCallbackAsync(string id, CancellationToken ct) =>
        CallAsync("answerCallbackQuery", new { callback_query_id = id }, ct);

    public Task RemoveButtonsAsync(long chatId, long messageId, CancellationToken ct) =>
        CallAsync("editMessageReplyMarkup", new { chat_id = TelegramNumber(chatId), message_id = messageId,
            reply_markup = new { inline_keyboard = Array.Empty<object>() } }, ct);

    private async Task<TelegramSendResult> SendAsync(long chatId, string text, long? replyToMessageId,
        IReadOnlyList<TelegramInlineButton>? buttons, CancellationToken ct,
        IReadOnlyList<TelegramBoldSpan>? bold = null, bool forceReply = false, long? threadId = null)
    {
        var privateTopic = threadId.HasValue;
        var validDestination = privateTopic ? chatId > 0 && threadId > 0 && replyToMessageId > 0 : chatId < 0;
        if (!validDestination || string.IsNullOrWhiteSpace(text) || text.Length > 3500)
            return new("Rejected", "message_invalid");
        var body = new Dictionary<string, object> { ["chat_id"] = TelegramNumber(chatId), ["text"] = text,
            ["link_preview_options"] = new { is_disabled = true } };
        if (privateTopic)
        {
            body["message_thread_id"] = threadId!.Value;
            body["protect_content"] = true;
        }
        if (replyToMessageId is > 0) body["reply_parameters"] = new { message_id = replyToMessageId, allow_sending_without_reply = false };
        if (bold is { Count: > 0 })
            body["entities"] = bold.Select(span => new { type = "bold", offset = span.Offset, length = span.Length }).ToArray();
        if (forceReply && replyToMessageId is > 0 && buttons is null)
            body["reply_markup"] = new { force_reply = true, selective = true };
        if (buttons is not null)
        {
            if (buttons.Count is < 1 or > 6 || buttons.Any(button => string.IsNullOrWhiteSpace(button.Text)
                || (button.CallbackData is { } data ? button.Url is not null || System.Text.Encoding.UTF8.GetByteCount(data) is < 1 or > 64
                    : !Uri.TryCreate(button.Url, UriKind.Absolute, out var url) || url.Scheme is not ("https" or "http"))))
                return new("Rejected", "keyboard_invalid");
            body["reply_markup"] = new { inline_keyboard = buttons
                .Select(button => button.CallbackData is { } data
                    ? (object)new { text = button.Text, callback_data = data }
                    : new { text = button.Text, url = button.Url })
                .Chunk(buttons.Count <= 3 ? 3 : 2).ToArray() };
        }
        HttpRequestMessage request;
        try { request = await CreateRequestAsync("sendMessage", body, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception error) when (error is TelegramTransportUnavailableException or IOException
            or UnauthorizedAccessException or ArgumentException)
        { return new("Rejected", "transport_unconfigured"); }
        using (request)
        {
            try
            {
                // No retry handler, redirect or client idempotency claim. A claimed send crosses the network once.
                using var response = await client.SendAsync(request, ct);
                var status = (int)response.StatusCode;
                if (status >= 500 || status == 408 || status is >= 300 and < 400)
                    return new("Uncertain", "transport_acceptance_unknown");
                JsonDocument? json = null;
                try { json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct)); }
                catch (JsonException) when (status is >= 400 and < 500) { return Rejected(status, null); }
                using (json)
                {
                    var data = json.RootElement;
                    if (status is >= 400 and < 500) return Rejected(status, data);
                    if (!data.TryGetProperty("ok", out var ok) || ok.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                        return new("Uncertain", "acknowledgement_invalid");
                    if (!ok.GetBoolean())
                        return data.TryGetProperty("error_code", out var code) && code.TryGetInt32(out var errorCode)
                            && errorCode is >= 400 and < 500 && errorCode != 408 ? Rejected(errorCode, data)
                            : new("Uncertain", "transport_acceptance_unknown");
                    var result = data.GetProperty("result");
                    var id = result.GetProperty("message_id").GetInt64();
                    var destination = result.GetProperty("chat").GetProperty("id").GetInt64();
                    var matchesTopic = !privateTopic ||
                        result.GetProperty("chat").GetProperty("type").GetString() == "private"
                        && result.GetProperty("message_thread_id").GetInt64() == threadId;
                    return id > 0 && destination == chatId && matchesTopic ? new("Confirmed", "telegram_accepted", id)
                        : new("Uncertain", "acknowledgement_invalid", PausePairing: true);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception error) when (error is HttpRequestException or TaskCanceledException or IOException
                or JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
            { return new("Uncertain", "transport_acceptance_unknown"); }
        }
    }

    private static TelegramSendResult Rejected(int status, JsonElement? data)
    {
        var migration = data is { ValueKind: JsonValueKind.Object } value
            && value.TryGetProperty("parameters", out var parameters) && parameters.ValueKind == JsonValueKind.Object
            && parameters.TryGetProperty("migrate_to_chat_id", out _);
        if (migration) return new("Rejected", "destination_migrated", PausePairing: true);
        int? retry = null;
        if (status == 429 && data is { ValueKind: JsonValueKind.Object } root
            && root.TryGetProperty("parameters", out var p) && p.ValueKind == JsonValueKind.Object
            && p.TryGetProperty("retry_after", out var after) && after.ValueKind == JsonValueKind.Number && after.TryGetInt32(out var seconds) && seconds is > 0 and <= 86400) retry = seconds;
        return new("Rejected", status == 429 ? "rate_limited" : status is 401 or 403 ? "bot_access_denied" : "request_rejected",
            Retryable: status == 429, RetryAfterSeconds: retry, PausePairing: status is 401 or 403);
    }
}
