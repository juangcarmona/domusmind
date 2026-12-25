using System.Globalization;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Application.Features.Chats.Telegram;

/// <summary>
/// Answers a Telegram home request through the Operation port. The caller is the verified, bound member of the paired group
/// (actor, audience and grant were checked by <see cref="TelegramReadAuthority"/> first); the module checks the household,
/// the home and the entity again. No model runs and nothing is written (UC-ASK-ABOUT-THE-HOME).
/// </summary>
public sealed class TelegramHomeAnswers(IHomeConversations homes)
{
    public async Task<string> AnswerAsync(AuthorizedTelegramRead authorization, TelegramHomeRequest request, CancellationToken ct)
    {
        if (authorization.RequesterUserId is not { } user) return "I can only answer home questions for a person in this group.";
        var asker = new HomeAsker(authorization.Pairing.FamilyId, user, HomeChannel.Telegram, authorization.Pairing.Id);
        switch (request)
        {
            case TelegramHomeRequest.Read read:
                return Render(await homes.ReadAsync(asker, new HomeReadQuestion(read.Room, read.Kind, read.Home), ct), read);
            default:
                return "I could not understand that home request.";
        }
    }

    internal static string Render(HomeReadAnswer answer, TelegramHomeRequest.Read question) => answer.Outcome switch
    {
        HomeReadOutcome.Available when answer.Reading is { } r =>
            $"{Title(r.Room)} {r.Kind}: {r.Value}{(string.IsNullOrEmpty(r.Unit) ? "" : " " + r.Unit)}\n" +
            $"Home: {r.Home}. Source: {r.Source}. Reported {Ago(r.Age)} ({r.ObservedAt.ToUniversalTime():yyyy-MM-dd HH:mm} UTC).",
        HomeReadOutcome.Ambiguous => "More than one home matches. Ask again naming the home, for example: \"what is the "
            + $"{question.Kind} in the {question.Room} at the {answer.Homes?.FirstOrDefault() ?? "main house"}\". Homes: {string.Join(", ", answer.Homes ?? [])}.",
        _ when answer.Reason == HomeUnavailableReason.Unreachable => question.Kind.Equals("presence", StringComparison.OrdinalIgnoreCase)
            ? "The home cannot be reached, so presence is unknown. That does not mean nobody is there."
            : "The home cannot be reached, so the answer is unknown.",
        _ => "That is not available. If it is new, a manager has to classify it before anyone can read it.",
    };

    internal static string Ago(TimeSpan age) => age.TotalMinutes < 1 ? "just now"
        : age.TotalHours < 1 ? Plural((int)age.TotalMinutes, "minute")
        : age.TotalDays < 1 ? Plural((int)age.TotalHours, "hour") : Plural((int)age.TotalDays, "day");

    private static string Plural(int count, string unit) => string.Create(CultureInfo.InvariantCulture, $"{count} {unit}{(count == 1 ? "" : "s")} ago");

    private static string Title(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
