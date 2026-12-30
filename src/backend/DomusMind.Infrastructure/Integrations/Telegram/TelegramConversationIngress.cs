using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;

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
                BotLeft = item.ChangedChat is not null && BotLeft(wire[item.Id], bot.Id),
            }).ToArray();
        }
        finally { Array.Clear(updates); }
    }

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
