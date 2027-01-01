using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed record TelegramPrivateTopicInput(long UpdateId, long ChatId, long SenderId, long ThreadId,
    long MessageId, DateTime SentAtUtc, string Text)
{
    internal static TelegramPrivateTopicInput? Read(JsonElement update, TelegramBotIdentity bot, bool enabled)
    {
        if (!enabled || !bot.HasPrivateTopics || !Number(update, "update_id", out var updateId) ||
            updateId is < 0 or long.MaxValue || !Object(update, "message", out var message)
            || UnsupportedFields.Any(property => message.TryGetProperty(property, out _))
            || !Object(message, "from", out var sender) || !Flag(sender, "is_bot", JsonValueKind.False)
            || !Number(sender, "id", out var senderId) || senderId <= 0
            || !Object(message, "chat", out var chat) || TextValue(chat, "type") != "private"
            || !Number(chat, "id", out var chatId) || chatId != senderId
            || !Flag(message, "is_topic_message", JsonValueKind.True)
            || !Number(message, "message_thread_id", out var threadId) || threadId <= 0
            || !Number(message, "message_id", out var messageId) || messageId <= 0
            || !Number(message, "date", out var sent) || sent is < 0 or > 253402300799
            || TextValue(message, "text")?.Trim() is not { Length: > 0 and <= 4000 } text)
            return null;

        return new(updateId, chatId, senderId, threadId, messageId, DateTimeOffset.FromUnixTimeSeconds(sent).UtcDateTime, text);
    }

    private static readonly string[] UnsupportedFields =
    [
        "sender_chat", "is_automatic_forward", "via_bot", "edit_date", "business_connection_id",
        "forward_origin", "forward_from", "forward_from_chat", "forward_sender_name", "forward_date",
        "animation", "audio", "document", "photo", "sticker", "video", "video_note", "voice",
        "contact", "location", "venue", "poll", "dice", "game", "paid_media", "story",
    ];

    private static bool Object(JsonElement json, string key, out JsonElement value)
    {
        value = default;
        return json.ValueKind == JsonValueKind.Object && json.TryGetProperty(key, out value)
            && value.ValueKind == JsonValueKind.Object;
    }

    private static bool Number(JsonElement json, string key, out long value)
    {
        value = 0;
        return json.ValueKind == JsonValueKind.Object && json.TryGetProperty(key, out var item)
            && item.ValueKind == JsonValueKind.Number && item.TryGetInt64(out value);
    }

    private static bool Flag(JsonElement json, string key, JsonValueKind value) =>
        json.TryGetProperty(key, out var item) && item.ValueKind == value;

    private static string? TextValue(JsonElement json, string key) =>
        json.TryGetProperty(key, out var item) && item.ValueKind == JsonValueKind.String ? item.GetString() : null;
}
