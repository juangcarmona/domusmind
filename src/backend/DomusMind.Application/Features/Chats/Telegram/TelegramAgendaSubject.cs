using System.Text.RegularExpressions;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramAgendaMember(Guid Id, string Name, string? PreferredName, bool IsPet = false)
{
    public string DisplayName => string.IsNullOrWhiteSpace(PreferredName) ? Name : PreferredName;
}

// Who the question is about. Words is the normalized question without its days.
public sealed record TelegramAgendaSubject(bool IsRequester, string Words, string? NamedPerson)
{
    private static readonly HashSet<string> NotNames = new(StringComparer.Ordinal)
        { "la", "el", "los", "las", "lo", "de", "del", "en", "para", "por", "que", "mi", "mis", "un", "una", "todo", "toda", "todos", "todas",
          "nuestra", "nuestro", "familia", "casa", "hogar", "cada", "algo", "a", "y", "hacer", "agenda",
          "este", "esta", "estos", "estas", "falta", "proximo", "proxima", "proximos", "proximas", "entre", "desde" };

    internal static TelegramAgendaSubject Read(string words)
    {
        var requester = Regex.IsMatch(words,
            @"\btengo\b|\bme\s+tocan?\b|\bestoy\s+libre\b|\bmi\s+(?:agenda|dia|calendario)\b|\bmis\s+(?:planes|eventos|citas)\b");
        var named = Regex.Match(words,
            @"\bque\s+(?:le\s+toca\s+a|tienen?(?:\s+que\s+hacer)?|hacen?)\s+(?<name>[a-z]+)|\b(?:agenda|planes)\s+(?:de|para)\s+(?<name>[a-z]+)|\besta\s+libre\s+(?<name>[a-z]+)");
        var name = named.Success && !NotNames.Contains(named.Groups["name"].Value) ? named.Groups["name"].Value : null;
        return new(requester, words, name);
    }

    // Returns the members asked about. None means the whole household. A problem is a question for the member.
    public (IReadOnlyList<Guid> People, string? Problem) Resolve(IReadOnlyList<TelegramAgendaMember> members, Guid? requesterId)
    {
        var matches = members.Select(member => (Member: member, Key: Keys(member).Where(IsMentioned).MaxBy(key => key.Length)))
            .Where(match => match.Key is not null).Select(match => (match.Member, Key: match.Key!)).ToArray();
        // "Vera López" names one member even when another one is called Vera.
        matches = matches.Where(match => !matches.Any(other => other.Key.Length > match.Key.Length
            && Contains(other.Key, match.Key))).ToArray();
        var repeated = matches.GroupBy(match => match.Key, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1);
        if (repeated is not null)
            return ([], "¿Por quién preguntas: " + string.Join(" o ", repeated.Select(match => TelegramAnswerText.SingleLine(match.Member.Name))) + "? Repite la pregunta con el nombre completo.");
        var people = matches.Select(match => match.Member.Id).ToHashSet();
        if (IsRequester && requesterId is { } own && members.Any(member => member.Id == own)) people.Add(own);
        if (people.Count == 0 && NamedPerson is not null)
            return ([], $"No encuentro a nadie en casa que se llame «{NamedPerson}». Repite la pregunta con su nombre.");
        return (people.ToArray(), null);
    }

    private static IEnumerable<string> Keys(TelegramAgendaMember member)
    {
        var full = Clean(member.Name);
        return new[] { full, full.Split(' ')[0], Clean(member.PreferredName ?? "") }.Where(key => key.Length > 1).Distinct(StringComparer.Ordinal);
    }
    private static string Clean(string value) => Regex.Replace(TelegramQuestion.Normalize(value), @"\s+", " ").Trim();
    // An article before the word means the thing and not the person: "la luz".
    private bool IsMentioned(string key) => Regex.IsMatch(Words, $@"(?<!\b(?:el|la|los|las|un|una|mi)\s+)(?<![\p{{L}}\p{{N}}]){Regex.Escape(key)}(?![\p{{L}}\p{{N}}])");
    private static bool Contains(string longer, string key) => Regex.IsMatch(longer, $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(key)}(?![\p{{L}}\p{{N}}])");
}
