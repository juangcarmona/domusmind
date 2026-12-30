using System.Text.RegularExpressions;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Knowledge.RememberedFacts;

internal sealed partial class HomeReferenceStatements : IPrivateRequestContextFilter
{
    public bool ExcludeEarlierQuestion(string text) => HomeName(text) is not null;

    internal static string? HomeName(string text)
    {
        if (Statement().Match(text.Trim()) is not { Success: true } match) return null;
        return match.Groups["home"].Value.Trim();
    }

    [GeneratedRegex(@"^(?:recuerda que (?:la caldera (?:es|se refiere a) la de|cuando digo la caldera me refiero a la de)|remember that the boiler (?:is|means) the one in) (?<home>[\p{L}\p{M}\p{N}][\p{L}\p{M}\p{N} -]{0,119})\.?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Statement();
}
