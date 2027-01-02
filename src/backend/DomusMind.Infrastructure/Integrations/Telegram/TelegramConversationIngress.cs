using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using static DomusMind.Application.Features.Chats.Telegram.TelegramMentionFilter;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public static class TelegramConversationIngress
{
    public static IReadOnlyList<TelegramIngressUpdate> Normalize(JsonElement[] updates, TelegramBotIdentity bot,
        bool allowPdfImports = false, bool allowPdfHelp = false)
    {
        try
        {
            var normalized = TelegramMentionFilter.Normalize(updates.ToArray(), bot, allowPdfImports, allowPdfHelp);
            var wire = updates.ToDictionary(TelegramMentionFilter.UpdateId);
            return normalized.Select(item => item with
            {
                OrdinaryText = item.Message is null && item.ChangedChat is null
                    ? TelegramMentionFilter.Read(wire[item.Id], bot, includeOrdinary: true) : null,
                ChangedMembers = item.ChangedChat is not null ? ChangedMembers(wire[item.Id]) : null,
                BotLeft = item.ChangedChat is not null && BotLeft(wire[item.Id], bot.Id),
            }).ToArray();
        }
        finally { Array.Clear(updates); }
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

    private static bool BotLeft(JsonElement update, long botId) =>
        update.TryGetProperty("my_chat_member", out var change) && change.ValueKind == JsonValueKind.Object
            && change.TryGetProperty("new_chat_member", out var member) && member.ValueKind == JsonValueKind.Object
            && member.TryGetProperty("status", out var status) && status.ValueKind == JsonValueKind.String
            && status.GetString() is "left" or "kicked"
        || update.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.Object
            && message.TryGetProperty("left_chat_member", out var left) && left.ValueKind == JsonValueKind.Object
            && left.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.Number
            && id.TryGetInt64(out var user) && user == botId;
}
