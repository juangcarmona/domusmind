using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using static DomusMind.Application.Features.Chats.Telegram.TelegramMentionFilter;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramCallbackPress(string Id, long ChatId = 0, long SenderId = 0,
    long MessageId = 0, Guid? Origin = null, string? Choice = null)
{
    public TelegramOriginalText? ToOriginal(DateTime receivedAtUtc) => Origin is { } origin && Choice is { } choice
        ? new(ChatId, SenderId, MessageId, receivedAtUtc, choice, null, false,
            ReplyToBotMessageId: MessageId, CallbackOrigin: origin)
        : null;
}

public static class TelegramFamilyInteraction
{
    public const string ConfirmAgendaAssignment = "confirm-agenda-assignment";
    public const string Undo = "undo";

    public static string? PlanReply(string text) => text.Trim().ToLowerInvariant() switch
    {
        "sí" or "si" or "yes" => "accept",
        "no" => "cancel",
        _ => null,
    };

    internal static TelegramCallbackPress? ReadCallback(JsonElement update, TelegramBotIdentity bot)
    {
        if (!Object(update, "callback_query", out var callback) || ReadString(callback, "id") is not { Length: > 0 and <= 128 } id)
            return null;

        var invalid = new TelegramCallbackPress(id);
        if (!Object(callback, "from", out var sender) || !Number(sender, "id", out var actor) || actor <= 0
            || !sender.TryGetProperty("is_bot", out var isBot) || isBot.ValueKind != JsonValueKind.False
            || !Object(callback, "message", out var message)
            || !Number(message, "date", out var date) || date <= 0
            || !Number(message, "message_id", out var messageId) || messageId <= 0
            || !Object(message, "from", out var author) || !Number(author, "id", out var authorId) || authorId != bot.Id
            || !Object(message, "chat", out var chat) || !Number(chat, "id", out var chatId) || chatId >= 0
            || ReadString(chat, "type") is not ("group" or "supergroup")
            || ReadString(callback, "data") is not { } data)
            return invalid;
        if (data.Length == 20 && data.StartsWith("ha:", StringComparison.Ordinal)
            && data[3..19].All(char.IsAsciiHexDigit) && data[^1] is 'y' or 'x')
            return new(id, chatId, actor, messageId, Guid.Empty, data[3..]);

        if (data.Length != 36 || !Guid.TryParseExact(data.AsSpan(3, 32), "N", out var origin)) return invalid;
        var choice = (data[..3], data[35..]) switch
        {
            ("ra:", "y") => ConfirmAgendaAssignment,
            ("rd:", "t") => "/today",
            ("rd:", "n") => "/tomorrow",
            ("rd:", "l") => "/lists",
            ("fa:", "y") => "accept",
            ("fa:", "x") => "cancel",
            ("fa:", "u") => Undo,
            ("fa:", "1" or "2" or "3" or "4" or "5") => data[35..],
            _ => null,
        };
        return choice is null ? invalid : new(id, chatId, actor, messageId, origin, choice);
    }

    private static bool Object(JsonElement item, string key, out JsonElement value) =>
        item.TryGetProperty(key, out value) && value.ValueKind == JsonValueKind.Object;

    private static string? ReadString(JsonElement item, string key) =>
        item.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
