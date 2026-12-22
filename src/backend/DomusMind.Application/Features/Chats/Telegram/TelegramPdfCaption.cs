using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Documents;

namespace DomusMind.Application.Features.Chats.Telegram;

internal static class TelegramPdfCaption
{
    internal const string Family = "guarda para la familia:";
    internal const string Private = "guarda en privado:";
    internal const string Search = "guarda y permite buscar para la familia:";

    internal static (TelegramOriginalPdf? Pdf, TelegramOriginalText? Help) Read(JsonElement update, TelegramBotIdentity bot)
    {
        var original = TelegramMentionFilter.OriginalMessage(update);
        if (original is not { } m || !m.Message.TryGetProperty("document", out var file)
            || file.ValueKind != JsonValueKind.Object || m.Message.TryGetProperty("media_group_id", out _)
            || !TelegramMentionFilter.Number(file, "file_size", out var bytes)
            || bytes <= 0 || bytes > DocumentPilotLimits.PdfBytes
            || !TryText(file, "file_id", out var fileId) || fileId.Length > 512
            || fileId.Any(letter => !char.IsAsciiLetterOrDigit(letter) && letter is not ('_' or '-'))
            || !TryText(m.Message, "caption", out var caption) || caption.Length > 4096)
            return default;

        var mention = "@" + bot.Username;
        if (!TelegramMentionFilter.HasBotMention(m.Message, "caption_entities", caption, bot))
            return default;

        if (caption.Length <= 512 && caption.Length > mention.Length && char.IsWhiteSpace(caption[mention.Length])
            && caption.StartsWith(mention, StringComparison.OrdinalIgnoreCase)
            && TelegramMentionFilter.HasBotMention(m.Message, "caption_entities", caption, bot, startsCaption: true))
        {
            var suffix = caption.AsSpan(mention.Length).TrimStart();
            foreach (var (prefix, shared, search) in Captions)
            {
                if (!suffix.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                var title = suffix[prefix.Length..].Trim().ToString();
                if (title.Length is < 1 or > 160 || title.Any(char.IsControl)) break;
                return (new TelegramOriginalPdf(m.ChatId, m.SenderId, m.MessageId, m.SentAtUtc, fileId, bytes,
                    title, shared, search), null);
            }
        }
        if (!(TryText(file, "mime_type", out var mediaType) && mediaType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase))
            && !(TryText(file, "file_name", out var name) && name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)))
            return default;
        return (null, new(m.ChatId, m.SenderId, m.MessageId, m.SentAtUtc, "", null, true, HelpTopic: TelegramHelpTopic.PdfCaption));
    }

    private static readonly (string Prefix, bool Shared, bool Search)[] Captions =
    [
        (Family, true, false),
        (Private, false, false),
        (Search, true, true),
    ];

    private static bool TryText(JsonElement element, string property, out string value)
    {
        value = "";
        if (!element.TryGetProperty(property, out var text) || text.ValueKind != JsonValueKind.String) return false;
        value = text.GetString()!;
        return value.Length > 0;
    }
}
