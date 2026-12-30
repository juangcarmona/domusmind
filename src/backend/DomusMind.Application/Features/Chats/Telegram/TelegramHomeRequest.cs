using System.Text.RegularExpressions;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Application.Features.Chats.Telegram;

/// <summary>A bounded plain-text home request. Room and home names are resolved by the Operation module.</summary>
public abstract record TelegramHomeRequest
{
    public sealed record Read(string Room, string Kind, string? Home) : TelegramHomeRequest;

    public sealed record Temperature(IReadOnlyList<string> Rooms, string? Home, bool NeedsRoomNames = false) : TelegramHomeRequest;

    /// <summary>Asks to act on a device. Nothing is sent: the member is shown the action and confirms it with a code.</summary>
    public sealed record Act(HomeActionVerb Verb, string Room, string Kind, string? Home) : TelegramHomeRequest;

    /// <summary>The member's own confirmation or cancellation of an action shown to them.</summary>
    public sealed record Decide(string Code, bool Cancel) : TelegramHomeRequest;

    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly Regex Mention = new(@"@[\p{L}\p{N}_]{1,32}", Options);
    private static readonly Regex ReadPattern = new(
        @"^(?:what(?:'s| is| are| was)|show me|tell me|give me)\s+(?:the\s+)?(?:current\s+)?(?<kind>[a-z]+)\s+(?:in|of|at)\s+(?:the\s+)?(?<room>[a-z][a-z ]{0,60}?)(?:\s+at\s+(?:the\s+)?(?<home>[a-z][a-z ]{0,60}))?$", Options);
    private static readonly Regex PresencePattern = new(@"^(?:is\s+(?:there\s+)?)?(?:anyone|anybody|someone|somebody)\s+(?:at\s+)?home$|^who(?:'s| is)\s+(?:at\s+)?home$", Options);

    private static readonly Regex SpanishTemperature = new(
        @"^(?:(?:qu[eé] temperatura (?:hace|hay)|(?:cu[aá]l es|dime|mu[eé]strame) la temperatura)(?: (?:en|de|del) (?<place>.+))?|(?:c[oó]mo que no|por qu[eé] no) puedes (?:mirar|ver|consultar) (?:eh )?(?:la )?temperatura\b.*)$", Options);
    private static readonly Regex SpanishRoomSeparator = new(@"\s*,\s*(?:y\s+)?|\s+y\s+", Options);
    private static readonly Regex SpanishRoomPrefix = new(@"^(?:en )?(?:(?:el|la|los|las) )?", Options);
    private static readonly Regex GenericSpanishRooms = new(@"^(?:habitaciones|dormitorios|cuartos)$", Options);

    private static readonly Regex DecidePattern = new(@"^(?<what>confirm|cancel)\s+home\s+action\s+(?<code>[0-9a-f]{16})$", Options);
    private static readonly Regex ActPattern = new(
        @"^(?:(?<on>turn\s+on|switch\s+on)|(?<off>turn\s+off|switch\s+off)|(?<open>open)|(?<close>close|shut)|(?<lock>lock)|(?<unlock>unlock))\s+(?:the\s+)?(?<room>[a-z][a-z ]{0,60}?)\s+(?<kind>[a-z]+?)(?:s)?(?:\s+at\s+(?:the\s+)?(?<home>[a-z][a-z ]{0,60}))?$", Options);

    /// <summary>Recognises a home request. Actions are only recognised when <paramref name="actionsAvailable"/> is set.</summary>
    public static TelegramHomeRequest? Parse(string original, bool actionsAvailable = false)
    {
        var request = ParseAny(original);
        return request is Read or Temperature || actionsAvailable ? request : null;
    }

    private static TelegramHomeRequest? ParseAny(string original)
    {
        if (string.IsNullOrWhiteSpace(original) || original.Length > 420) return null;
        var text = Regex.Replace(Mention.Replace(original, " "), @"\s+", " ").Trim().TrimEnd('?', '!', '.').Trim();
        text = Regex.Replace(text, @"^(?:please|hey|hi|hello)[ ,]+", string.Empty, Options);
        var temperature = SpanishTemperature.Match(text.TrimStart('¿', '¡'));
        if (temperature.Success) return ParseTemperature(temperature.Groups["place"].Value);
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

    private static Temperature ParseTemperature(string place)
    {
        if (string.IsNullOrEmpty(place)) return new([], null);
        var homeSeparator = place.LastIndexOf(" de ", StringComparison.OrdinalIgnoreCase);
        var roomsText = homeSeparator < 0 ? place : place[..homeSeparator];
        var home = homeSeparator < 0 ? null : place[(homeSeparator + 4)..];
        roomsText = Regex.Replace(roomsText, @" de la (?:casa|vivienda)$", "", Options);
        var locations = SpanishRoomSeparator.Split(roomsText)
            .Select(room => SpanishRoomPrefix.Replace(room.Trim(), "")).Where(room => room.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (locations.Length > 8 || home is null && locations.Length > 1)
            return new([], home);

        var rooms = locations.Where(room => !GenericSpanishRooms.IsMatch(room) && !IsGenericHome(room)).ToArray();
        return new(rooms, home, locations.Any(GenericSpanishRooms.IsMatch));
    }

    private static bool IsGenericHome(string name) =>
        Regex.IsMatch(name, @"^(?:una )?(?:casa|vivienda)$", Options);

}

public interface ITelegramHomeAnswers
{
    Task<(string Text, IReadOnlyList<HomeReadRevision>? Disclosure)> AnswerAsync(
        AuthorizedTelegramRead authorization, TelegramHomeRequest request, CancellationToken ct, string language);
}
