using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Documents;

namespace DomusMind.Application.Features.Chats.Telegram;

internal static class TelegramPdfCaption
{
    internal const string Family = "guarda para la familia:";
    internal const string Private = "guarda en privado:";
    internal const string Search = "guarda y permite buscar para la familia:";

    internal static (TelegramOriginalPdf? Pdf, TelegramOriginalText? Help) Read(JsonElement update, TelegramBotIdentity bot,
        bool allowAutomaticIntake)
    {
        var original = TelegramMentionFilter.OriginalMessage(update, allowForwardedPdf: allowAutomaticIntake);
        if (original is not { } m || !m.Message.TryGetProperty("document", out var file)
            || file.ValueKind != JsonValueKind.Object || m.Message.TryGetProperty("media_group_id", out _)
            || !TelegramMentionFilter.Number(file, "file_size", out var bytes)
            || bytes <= 0 || bytes > DocumentPilotLimits.PdfBytes
            || !TryText(file, "file_id", out var fileId) || fileId.Length > 512
            || fileId.Any(letter => !char.IsAsciiLetterOrDigit(letter) && letter is not ('_' or '-'))
            || IsForwardedFromBot(m.Message))
            return default;

        TryText(m.Message, "caption", out var caption);
        TryText(file, "file_name", out var filename);
        var captionMention = !m.Forwarded && caption.Length <= 4096
            && TelegramMentionFilter.HasBotMention(m.Message, "caption_entities", caption, bot);
        if (captionMention && ReadCommand(caption, m.Message, bot) is { } command)
            return (Pdf(command.Title, command.Shared, command.Search), null);

        if (!(TryText(file, "mime_type", out var mediaType) && mediaType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase))
            && !filename.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return default;
        var title = FilenameTitle(filename) ?? (m.Forwarded || captionMention ? null : SafeTitle(caption)) ?? "Documento PDF";
        // A missing title or mention entity on an intended private save must never turn it into a family upload.
        var pdf = allowAutomaticIntake && (m.Forwarded || !RequestsPrivateSave(caption, bot.Username))
            ? Pdf(title, shared: true, search: true) : null;
        var help = captionMention
            ? new TelegramOriginalText(m.ChatId, m.SenderId, m.MessageId, m.SentAtUtc, "", null, true,
                HelpTopic: TelegramHelpTopic.PdfCaption)
            : null;
        return (pdf, help);

        TelegramOriginalPdf Pdf(string title, bool shared, bool search) =>
            new(m.ChatId, m.SenderId, m.MessageId, m.SentAtUtc, fileId, bytes, title, shared, search);
    }

    private static (string Title, bool Shared, bool Search)? ReadCommand(string caption, JsonElement message,
        TelegramBotIdentity bot)
    {
        var mention = "@" + bot.Username;
        if (caption.Length is > 512 || caption.Length <= mention.Length || !char.IsWhiteSpace(caption[mention.Length])
            || !caption.StartsWith(mention, StringComparison.OrdinalIgnoreCase)
            || !TelegramMentionFilter.HasBotMention(message, "caption_entities", caption, bot, startsCaption: true))
            return null;

        var suffix = caption.AsSpan(mention.Length).TrimStart();
        foreach (var (prefix, shared, search) in Captions)
        {
            if (!suffix.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            return SafeTitle(suffix[prefix.Length..].ToString()) is { } title ? (title, shared, search) : null;
        }
        return null;
    }

    private static string? FilenameTitle(string filename)
    {
        var name = filename.AsSpan().Trim();
        name = name[(name.LastIndexOfAny('/', '\\') + 1)..];
        if (name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        return SafeTitle(name.ToString());
    }

    private static bool RequestsPrivateSave(string caption, string username)
    {
        var text = caption.AsSpan().TrimStart();
        var mention = "@" + username;
        if (text.StartsWith(mention, StringComparison.OrdinalIgnoreCase))
        {
            text = text[mention.Length..].TrimStart();
            if (!text.IsEmpty && text[0] is ',' or ':') text = text[1..].TrimStart();
        }
        return text.StartsWith("guarda en privado", StringComparison.OrdinalIgnoreCase);
    }

    private static string? SafeTitle(string value)
    {
        var title = value.Trim();
        return title.Length is > 0 and <= 160 && !title.Any(char.IsControl) ? title : null;
    }

    private static bool IsForwardedFromBot(JsonElement message) =>
        message.TryGetProperty("forward_from", out var legacy) && IsBot(legacy)
        || message.TryGetProperty("forward_origin", out var origin) && origin.ValueKind == JsonValueKind.Object
            && origin.TryGetProperty("sender_user", out var sender) && IsBot(sender);

    private static bool IsBot(JsonElement user) => user.ValueKind == JsonValueKind.Object
        && user.TryGetProperty("is_bot", out var bot) && bot.ValueKind == JsonValueKind.True;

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
