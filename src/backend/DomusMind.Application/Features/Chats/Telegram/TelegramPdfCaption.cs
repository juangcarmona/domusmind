using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Documents;

namespace DomusMind.Application.Features.Chats.Telegram;

internal static class TelegramPdfCaption
{
    internal static TelegramOriginalPdf? Read(JsonElement update, TelegramBotIdentity bot)
    {
        var original = TelegramMentionFilter.OriginalMessage(update);
        if (original is not { } m || !m.Message.TryGetProperty("document", out var file)
            || file.ValueKind != JsonValueKind.Object || m.Message.TryGetProperty("media_group_id", out _)
            || !TelegramMentionFilter.Number(file, "file_size", out var bytes)
            || bytes <= 0 || bytes > DocumentPilotLimits.PdfBytes
            || !TryText(file, "file_id", out var fileId) || fileId.Length > 512
            || fileId.Any(letter => !char.IsAsciiLetterOrDigit(letter) && letter is not ('_' or '-'))
            || !TryText(m.Message, "caption", out var caption) || caption.Length > 512)
            return null;

        var mention = "@" + bot.Username;
        if (!caption.StartsWith(mention, StringComparison.OrdinalIgnoreCase)
            || caption.Length <= mention.Length || !char.IsWhiteSpace(caption[mention.Length])
            || !TelegramMentionFilter.HasBotMention(m.Message, "caption_entities", caption, bot, startsCaption: true))
            return null;

        var suffix = caption.AsSpan(mention.Length).TrimStart();
        foreach (var (prefix, shared, search) in Captions)
        {
            if (!suffix.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            var title = suffix[prefix.Length..].Trim().ToString();
            if (title.Length is < 1 or > 160 || title.Any(char.IsControl)) return null;
            return new TelegramOriginalPdf(m.ChatId, m.SenderId, m.MessageId, m.SentAtUtc, fileId, bytes,
                title, shared, search);
        }
        return null;
    }

    private static readonly (string Prefix, bool Shared, bool Search)[] Captions =
    [
        ("guarda para la familia:", true, false),
        ("guarda en privado:", false, false),
        ("guarda y permite buscar para la familia:", true, true),
    ];

    private static bool TryText(JsonElement element, string property, out string value)
    {
        value = "";
        if (!element.TryGetProperty(property, out var text) || text.ValueKind != JsonValueKind.String) return false;
        value = text.GetString()!;
        return value.Length > 0;
    }
}
