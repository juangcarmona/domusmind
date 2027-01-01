using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramOriginalText(long ChatId, long SenderId, long MessageId,
    DateTime SentAtUtc, string Text, string? Nonce, bool IsMention, bool StartsWithBotMention = false,
    TelegramHelpTopic? HelpTopic = null, long? ReplyToBotMessageId = null, Guid? CallbackOrigin = null);

public sealed record TelegramOriginalPdf(long ChatId, long SenderId, long MessageId, DateTime SentAtUtc,
    string FileId, long Bytes, string ProposedTitle, bool ShareWithFamily, bool AllowGroupSearch);

public sealed record TelegramIngressUpdate(long Id, long? ChangedChat, TelegramOriginalText? Message,
    TelegramOriginalPdf? Pdf = null, TelegramCallbackPress? Callback = null, TelegramOriginalText? OrdinaryText = null, bool BotLeft = false,
    long[]? ChangedMembers = null);

public static class TelegramMentionFilter
{
    // Takes ownership of the wire array. No raw envelope survives into persistence/authorization.
    public static IReadOnlyList<TelegramIngressUpdate> Normalize(JsonElement[] updates, TelegramBotIdentity bot,
        bool allowPdfImports = false, bool allowPdfHelp = false)
    {
        try
        {
            if (updates.Length > 100) throw new TelegramTransportUnavailableException();
            var normalized = new List<TelegramIngressUpdate>(updates.Length);
            foreach (var update in updates)
            {
                var id = UpdateId(update);
                var changedChat = ChangedChat(update);
                if ((update.TryGetProperty("chat_member", out _) || update.TryGetProperty("my_chat_member", out _))
                    && changedChat is null) throw new TelegramTransportUnavailableException();
                var (pdf, help) = changedChat is null && (allowPdfImports || allowPdfHelp)
                    ? TelegramPdfCaption.Read(update, bot, allowPdfImports) : default;
                normalized.Add(new(id, changedChat, Read(update, bot) ?? (allowPdfHelp ? help : null), allowPdfImports ? pdf : null, TelegramFamilyInteraction.ReadCallback(update, bot),
                    ChangedMembers: changedChat is not null ? ChangedMembers(update) : null));
            }
            if (normalized.Select(x => x.Id).Distinct().Count() != normalized.Count)
                throw new TelegramTransportUnavailableException();
            return normalized.OrderBy(x => x.Id).ToArray();
        }
        finally { Array.Clear(updates); }
    }

    public static TelegramOriginalText? Read(JsonElement update, TelegramBotIdentity bot, bool includeOrdinary = false)
    {
        var original = OriginalMessage(update);
        if (original is not { } m || !m.Message.TryGetProperty("text", out var textJson)
            || textJson.ValueKind != JsonValueKind.String) return null;
        var text = textJson.GetString()!;
        if (text.Length is < 1 or > 4096 || HasAttachment(m.Message)) return null;
        var nonce = LinkNonce(text, bot.Username);
        var mention = HasBotMention(m.Message, "entities", text, bot);
        var command = TelegramDirectCommands.Parse(text, bot.Username) is not null &&
            m.Message.TryGetProperty("entities", out var commands) && commands.ValueKind == JsonValueKind.Array
            && commands.EnumerateArray().Any(entity => Type(entity) == "bot_command" && Range(entity, text.Length, out var start, out var length)
                && start == 0 && length == text.Length);
        if (nonce is null && !mention && !command)
        {
            if (!m.Message.TryGetProperty("reply_to_message", out var reply) || reply.ValueKind != JsonValueKind.Object
                || !Number(reply, "message_id", out var replyId) || replyId <= 0
                || !reply.TryGetProperty("from", out var sender) || sender.ValueKind != JsonValueKind.Object
                || !Number(sender, "id", out var fromId) || fromId != bot.Id)
                return includeOrdinary ? new(m.ChatId, m.SenderId, m.MessageId, m.SentAtUtc, text, null, false) : null;
            return new(m.ChatId, m.SenderId, m.MessageId, m.SentAtUtc, text, null, false, ReplyToBotMessageId: replyId);
        }
        var explicitStart = mention && HasBotMention(m.Message, "entities", text, bot, startsCaption: true);
        var topic = explicitStart && TelegramHelp.IsCommand(text, bot.Username) ? TelegramHelpTopic.Commands : (TelegramHelpTopic?)null;
        return new(m.ChatId, m.SenderId, m.MessageId, m.SentAtUtc, topic is null ? text : "", nonce, mention || command, explicitStart, topic);
    }

    internal static OriginalHumanMessage? OriginalMessage(JsonElement update, bool allowForwardedPdf = false)
    {
        if (update.ValueKind != JsonValueKind.Object || !update.TryGetProperty("message", out var m)
            || m.ValueKind != JsonValueKind.Object || m.TryGetProperty("sender_chat", out _)
            || m.TryGetProperty("is_automatic_forward", out _)
            || m.TryGetProperty("via_bot", out _) || m.TryGetProperty("edit_date", out _)
            || !m.TryGetProperty("from", out var from) || from.ValueKind != JsonValueKind.Object
            || !from.TryGetProperty("is_bot", out var isBot) || isBot.ValueKind != JsonValueKind.False
            || !Number(from, "id", out var sender) || sender <= 0
            || !m.TryGetProperty("chat", out var chat) || chat.ValueKind != JsonValueKind.Object
            || !Number(chat, "id", out var chatId) || chatId >= 0
            || !chat.TryGetProperty("type", out var kind) || kind.ValueKind != JsonValueKind.String
            || kind.GetString() is not ("group" or "supergroup")
            || !Number(m, "message_id", out var messageId) || messageId <= 0
            || !Number(m, "date", out var sent) || sent < 0 || sent > 253402300799)
            return null;
        var forwarded = m.TryGetProperty("forward_origin", out _) || m.TryGetProperty("forward_from", out _)
            || m.TryGetProperty("forward_from_chat", out _) || m.TryGetProperty("forward_sender_name", out _)
            || m.TryGetProperty("forward_date", out _);
        if (forwarded && !allowForwardedPdf) return null;
        return new(m, chatId, sender, messageId, DateTimeOffset.FromUnixTimeSeconds(sent).UtcDateTime, forwarded);
    }

    internal sealed record OriginalHumanMessage(JsonElement Message, long ChatId, long SenderId,
        long MessageId, DateTime SentAtUtc, bool Forwarded);

    internal static bool HasBotMention(JsonElement message, string field, string text, TelegramBotIdentity bot,
        bool startsCaption = false)
    {
        if (!message.TryGetProperty(field, out var entities) || entities.ValueKind != JsonValueKind.Array) return false;
        var excluded = entities.EnumerateArray()
            .Where(e => Type(e) is "code" or "pre" or "blockquote" or "expandable_blockquote").ToArray();
        foreach (var e in entities.EnumerateArray())
        {
            if (!Range(e, text.Length, out var start, out var length) || (startsCaption && start != 0)) continue;
            if (excluded.Any(x => Range(x, text.Length, out var a, out var n) && start < a + n && a < start + length))
                continue;
            if (Type(e) == "mention" && text.AsSpan(start, length).Equals(
                ("@" + bot.Username).AsSpan(), StringComparison.OrdinalIgnoreCase)) return true;
            if (Type(e) == "text_mention" && e.TryGetProperty("user", out var user)
                && user.ValueKind == JsonValueKind.Object && Number(user, "id", out var id)
                && id == bot.Id && (!startsCaption || length == bot.Username.Length + 1)) return true;
        }
        return false;
    }

    private static long[]? ChangedMembers(JsonElement update)
    {
        if (update.TryGetProperty("chat_member", out var change)
            && change.ValueKind == JsonValueKind.Object
            && change.TryGetProperty("new_chat_member", out var member) && member.ValueKind == JsonValueKind.Object
            && member.TryGetProperty("user", out var user) && Number(user, "id", out var id))
        {
            if (change.TryGetProperty("old_chat_member", out var old) && Present(old) && Present(member)
                && old.TryGetProperty("user", out var previous) && Number(previous, "id", out var oldId) && oldId == id)
                return [];
            return [id];
        }
        if (!update.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object) return null;
        if (message.TryGetProperty("left_chat_member", out var left) && Number(left, "id", out var departed))
            return [departed];
        if (!message.TryGetProperty("new_chat_members", out var joined) || joined.ValueKind != JsonValueKind.Array) return null;
        var ids = new List<long>();
        foreach (var person in joined.EnumerateArray())
        {
            if (!Number(person, "id", out var added)) return null;
            ids.Add(added);
        }
        return ids.Count > 0 ? ids.ToArray() : null;
    }

    private static bool Present(JsonElement member) =>
        member.ValueKind == JsonValueKind.Object && member.TryGetProperty("status", out var status)
        && status.ValueKind == JsonValueKind.String
        && (status.GetString() is "creator" or "administrator" or "member"
            || status.GetString() == "restricted" && member.TryGetProperty("is_member", out var present)
                && present.ValueKind == JsonValueKind.True);

    public static long? ChangedChat(JsonElement update)
    {
        foreach (var key in new[] { "chat_member", "my_chat_member" })
            if (update.TryGetProperty(key, out var change) && change.ValueKind == JsonValueKind.Object
                && change.TryGetProperty("chat", out var chat) && chat.ValueKind == JsonValueKind.Object
                && Number(chat, "id", out var id)) return id;
        if (update.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.Object
            && (m.TryGetProperty("migrate_to_chat_id", out _) || m.TryGetProperty("migrate_from_chat_id", out _)
                || m.TryGetProperty("new_chat_members", out _) || m.TryGetProperty("left_chat_member", out _))
            && m.TryGetProperty("chat", out var c) && c.ValueKind == JsonValueKind.Object
            && Number(c, "id", out var cid)) return cid;
        return null;
    }

    public static long UpdateId(JsonElement update) => update.ValueKind == JsonValueKind.Object
        && Number(update, "update_id", out var id) && id is >= 0 and < long.MaxValue
        ? id : throw new TelegramTransportUnavailableException();
    internal static bool Number(JsonElement e, string key, out long value)
    { value = 0; return e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out value); }
    private static string? Type(JsonElement e) => e.ValueKind == JsonValueKind.Object
        && e.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String ? type.GetString() : null;
    private static bool Range(JsonElement e, int max, out int start, out int length)
    {
        start = length = 0;
        if (e.ValueKind != JsonValueKind.Object || !Number(e, "offset", out var a)
            || !Number(e, "length", out var n) || a < 0 || n < 1 || a > max || n > max - a) return false;
        start = (int)a; length = (int)n; return true;
    }
    private static string? LinkNonce(string text, string username)
    {
        var prefix = "/link@" + username + " ";
        if (!text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var value = text[prefix.Length..];
        return value.Length == 43 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_') ? value : null;
    }
    private static bool HasAttachment(JsonElement m) => new[] { "animation", "audio", "document", "photo", "sticker",
        "video", "video_note", "voice", "contact", "location", "venue", "poll", "dice", "game", "paid_media", "story" }
        .Any(key => m.TryGetProperty(key, out _));
}

public enum TelegramDirectCommand { Today, Tomorrow, Lists }

public static class TelegramDirectCommands
{
    public static TelegramDirectCommand? Parse(string text, string username)
    {
        if (text.EndsWith("@" + username, StringComparison.OrdinalIgnoreCase))
            text = text[..^(username.Length + 1)];
        return text switch
        {
            "/today" => TelegramDirectCommand.Today,
            "/tomorrow" => TelegramDirectCommand.Tomorrow,
            "/lists" => TelegramDirectCommand.Lists,
            _ => null,
        };
    }

    public static string Capability(TelegramDirectCommand command) =>
        command == TelegramDirectCommand.Lists ? "Lists" : "Agenda";
}
