using System.Text.RegularExpressions;

namespace DomusMind.Application.Features.Chats.Telegram;

/// <summary>
/// A request about a home, recognised from plain text without a model: a reading of one room and kind, or the presence of the
/// whole home. Phrase matching is deliberately narrow ("what is the temperature in the kitchen"); a request that does not match
/// falls through to the existing Telegram paths. The room and kind are the words a manager used when classifying the device.
/// </summary>
public abstract record TelegramHomeRequest
{
    public sealed record Read(string Room, string Kind, string? Home) : TelegramHomeRequest;

    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly Regex Mention = new(@"@[\p{L}\p{N}_]{1,32}", Options);
    private static readonly Regex ReadPattern = new(
        @"^(?:what(?:'s| is| are| was)|show me|tell me|give me)\s+(?:the\s+)?(?:current\s+)?(?<kind>[a-z]+)\s+(?:in|of|at)\s+(?:the\s+)?(?<room>[a-z][a-z ]{0,60}?)(?:\s+at\s+(?:the\s+)?(?<home>[a-z][a-z ]{0,60}))?$", Options);
    private static readonly Regex PresencePattern = new(@"^(?:is\s+(?:there\s+)?)?(?:anyone|anybody|someone|somebody)\s+(?:at\s+)?home$|^who(?:'s| is)\s+(?:at\s+)?home$", Options);

    public static TelegramHomeRequest? Parse(string original)
    {
        if (string.IsNullOrWhiteSpace(original) || original.Length > 420) return null;
        var text = Regex.Replace(Mention.Replace(original, " "), @"\s+", " ").Trim().TrimEnd('?', '!', '.').Trim();
        text = Regex.Replace(text, @"^(?:please|hey|hi|hello)[ ,]+", string.Empty, Options);
        if (PresencePattern.IsMatch(text)) return new Read("home", "presence", null);
        var match = ReadPattern.Match(text);
        return match.Success
            ? new Read(match.Groups["room"].Value.Trim(), match.Groups["kind"].Value, match.Groups["home"].Success ? match.Groups["home"].Value.Trim() : null)
            : null;
    }
}
