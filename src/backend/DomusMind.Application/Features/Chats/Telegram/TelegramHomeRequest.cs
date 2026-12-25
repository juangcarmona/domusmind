using System.Text.RegularExpressions;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Application.Features.Chats.Telegram;

/// <summary>
/// A request about a home, recognised from plain text without a model: a reading of one room and kind, or the presence of the
/// whole home. Phrase matching is deliberately narrow ("what is the temperature in the kitchen"); a request that does not match
/// falls through to the existing Telegram paths. The room and kind are the words a manager used when classifying the device.
/// </summary>
public abstract record TelegramHomeRequest
{
    public sealed record Read(string Room, string Kind, string? Home) : TelegramHomeRequest;

    /// <summary>Asks to act on a device. Nothing is sent: the member is shown the action and confirms it with a code.</summary>
    public sealed record Act(HomeActionVerb Verb, string Room, string Kind, string? Home) : TelegramHomeRequest;

    /// <summary>The member's own confirmation or cancellation of an action shown to them.</summary>
    public sealed record Decide(string Code, bool Cancel) : TelegramHomeRequest;

    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly Regex Mention = new(@"@[\p{L}\p{N}_]{1,32}", Options);
    private static readonly Regex ReadPattern = new(
        @"^(?:what(?:'s| is| are| was)|show me|tell me|give me)\s+(?:the\s+)?(?:current\s+)?(?<kind>[a-z]+)\s+(?:in|of|at)\s+(?:the\s+)?(?<room>[a-z][a-z ]{0,60}?)(?:\s+at\s+(?:the\s+)?(?<home>[a-z][a-z ]{0,60}))?$", Options);
    private static readonly Regex PresencePattern = new(@"^(?:is\s+(?:there\s+)?)?(?:anyone|anybody|someone|somebody)\s+(?:at\s+)?home$|^who(?:'s| is)\s+(?:at\s+)?home$", Options);

    private static readonly Regex DecidePattern = new(@"^(?<what>confirm|cancel)\s+home\s+action\s+(?<code>[0-9a-f]{16})$", Options);
    private static readonly Regex ActPattern = new(
        @"^(?:(?<on>turn\s+on|switch\s+on)|(?<off>turn\s+off|switch\s+off)|(?<open>open)|(?<close>close|shut)|(?<lock>lock)|(?<unlock>unlock))\s+(?:the\s+)?(?<room>[a-z][a-z ]{0,60}?)\s+(?<kind>[a-z]+?)(?:s)?(?:\s+at\s+(?:the\s+)?(?<home>[a-z][a-z ]{0,60}))?$", Options);

    /// <summary>Recognises a home request. Actions are only recognised when <paramref name="actionsAvailable"/> is set.</summary>
    public static TelegramHomeRequest? Parse(string original, bool actionsAvailable = false)
    {
        var request = ParseAny(original);
        return request is Read || actionsAvailable ? request : null;
    }

    private static TelegramHomeRequest? ParseAny(string original)
    {
        if (string.IsNullOrWhiteSpace(original) || original.Length > 420) return null;
        var text = Regex.Replace(Mention.Replace(original, " "), @"\s+", " ").Trim().TrimEnd('?', '!', '.').Trim();
        text = Regex.Replace(text, @"^(?:please|hey|hi|hello)[ ,]+", string.Empty, Options);
        if (PresencePattern.IsMatch(text)) return new Read("home", "presence", null);
        var decide = DecidePattern.Match(text);
        if (decide.Success) return new Decide(decide.Groups["code"].Value.ToLowerInvariant(), decide.Groups["what"].Value.Equals("cancel", StringComparison.OrdinalIgnoreCase));
        var act = ActPattern.Match(text);
        if (act.Success)
        {
            var verb = act.Groups["on"].Success ? HomeActionVerb.TurnOn : act.Groups["off"].Success ? HomeActionVerb.TurnOff
                : act.Groups["open"].Success ? HomeActionVerb.Open : act.Groups["close"].Success ? HomeActionVerb.Close
                : act.Groups["lock"].Success ? HomeActionVerb.Lock : HomeActionVerb.Unlock;
            return new Act(verb, act.Groups["room"].Value.Trim(), act.Groups["kind"].Value, act.Groups["home"].Success ? act.Groups["home"].Value.Trim() : null);
        }

        var match = ReadPattern.Match(text);
        return match.Success
            ? new Read(match.Groups["room"].Value.Trim(), match.Groups["kind"].Value, match.Groups["home"].Success ? match.Groups["home"].Value.Trim() : null)
            : null;
    }
}
