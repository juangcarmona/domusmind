using System.Globalization;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>
/// Answers a Telegram home request through the Operation port. The caller is the verified, bound member of the paired group
/// (actor, audience and grant were checked by <see cref="TelegramReadAuthority"/> first); the module checks the household,
/// the home and the entity again. No model runs and nothing is written (UC-ASK-ABOUT-THE-HOME).
/// </summary>
internal sealed class TelegramHomeAnswers(IHomeConversations homes, IHomeActions? actions = null) : ITelegramHomeAnswers
{
    public async Task<(string Text, IReadOnlyList<HomeReadRevision>? Disclosure)> AnswerAsync(AuthorizedTelegramRead authorization, TelegramHomeRequest request, CancellationToken ct, string language = "en")
    {
        if (authorization.RequesterUserId is not { } user) return ("I can only answer home questions for a person in this group.", null);
        var asker = new HomeAsker(authorization.Pairing.FamilyId, user, HomeChannel.Telegram, authorization.Pairing.Id);
        switch (request)
        {
            case TelegramHomeRequest.Read read:
                var answer = await homes.ReadAsync(asker, new HomeReadQuestion(read.Room, read.Kind, read.Home), ct);
                return (language == "es" ? RenderSpanish(answer, read) : Render(answer, read), answer.Disclosure);
            case TelegramHomeRequest.Temperature temperature:
                return await AnswerTemperatureAsync(asker, temperature, language, ct);
            case TelegramHomeRequest.Act act when actions is not null:
                return (RenderOffer(await actions.OfferAsync(asker, new HomeActionRequest(act.Room, act.Kind, act.Verb, act.Home), ct)), null);
            case TelegramHomeRequest.Decide decide when actions is not null:
                return (RenderDecision(decide.Cancel ? await actions.CancelAsync(asker, decide.Code, ct) : await actions.ConfirmAsync(asker, decide.Code, ct)), null);
            default:
                return ("I could not understand that home request.", null);
        }
    }

    private async Task<(string Text, IReadOnlyList<HomeReadRevision>? Disclosure)> AnswerTemperatureAsync(
        HomeAsker asker, TelegramHomeRequest.Temperature request, string language, CancellationToken ct)
    {
        var spanish = language == "es";
        var text = new List<string>();
        var disclosure = new HashSet<HomeReadRevision>();
        foreach (var room in request.Rooms)
        {
            var reading = new TelegramHomeRequest.Read(room, "temperature", request.Home);
            var answer = await homes.ReadAsync(asker, new HomeReadQuestion(reading.Room, reading.Kind, reading.Home), ct);
            var rendered = spanish ? RenderSpanish(answer, reading) : Render(answer, reading);
            text.Add(answer.Outcome == HomeReadOutcome.Available ? rendered : $"{Title(room)}. {rendered}");
            if (answer.Disclosure is { } proof) disclosure.UnionWith(proof);
        }

        if (request.NeedsRoomNames)
            text.Add(spanish ? "Indica qué habitaciones quieres consultar por su nombre." : "Name the rooms you want to check.");
        if (text.Count == 0)
            text.Add(spanish ? "Indica la vivienda y la habitación de las que quieres saber la temperatura."
                : "Name the home and room where you want to check the temperature.");
        return (string.Join("\n\n", text), disclosure.Count == 0 ? null : [.. disclosure]);
    }

    internal static string RenderOffer(HomeOfferAnswer answer) => answer.Status switch
    {
        HomeOfferStatus.Offered when answer.Offer is { } o =>
            $"{o.Description}. Nothing has been sent yet.\n" +
            $"To go ahead, write: @bot confirm home action {o.Code}\nTo drop it, write: @bot cancel home action {o.Code}\n" +
            $"Only you can confirm it, here in this group, until {o.ExpiresAt.ToUniversalTime():yyyy-MM-dd HH:mm} UTC.",
        HomeOfferStatus.SecurityOnlyInWebChats or HomeOfferStatus.SecurityOnlyForAdults =>
            "Security devices can only be used by adults from Chats in the web app. Nothing has been sent.",
        HomeOfferStatus.Ambiguous => "More than one device matches. Name the home, for example: \"turn off the living room light at the main house\". Nothing has been sent.",
        _ => "That is not available. If it is new, a manager has to classify it before anyone can use it. Nothing has been sent.",
    };

    internal static string RenderDecision(HomeConfirmAnswer answer) => answer.Status switch
    {
        HomeConfirmStatus.Done when answer.Reported is { } r =>
            $"Done: {answer.Description}.\nThe device reports: {r.Value} ({r.ObservedAt.ToUniversalTime():yyyy-MM-dd HH:mm} UTC).",
        HomeConfirmStatus.ResultUnknown =>
            $"Sent once: {answer.Description}. The result is unknown: the device did not report the new state"
            + (answer.Reported is { } r2 ? $" (it still reports {r2.Value})" : "") + ". It will not be sent again.",
        HomeConfirmStatus.NotSent => "Nothing was sent. The home could not be reached, refused it, or what you may do changed.",
        HomeConfirmStatus.AlreadyUsed => "That action was already confirmed. Nothing was sent now.",
        HomeConfirmStatus.Cancelled => $"The action was cancelled: {answer.Description}. Nothing was sent.",
        _ => "That action is not valid. It may be expired, cancelled, or not yours to confirm.",
    };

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

    private static string RenderSpanish(HomeReadAnswer answer, TelegramHomeRequest.Read question) => answer.Outcome switch
    {
        HomeReadOutcome.Available when answer.Reading is { } reading =>
            $"{Title(reading.Room)} · {KindInSpanish(reading.Kind)}: {StateInSpanish(reading.Value)}{(string.IsNullOrEmpty(reading.Unit) ? "" : " " + reading.Unit)}\n" +
            $"Casa: {reading.Home}. Fuente: {reading.Source}. Lectura de {AgoInSpanish(reading.Age)} ({reading.ObservedAt.ToUniversalTime():yyyy-MM-dd HH:mm} UTC).",
        HomeReadOutcome.Ambiguous => $"Hay más de una casa que coincide. Indica cuál: {string.Join(", ", answer.Homes ?? [])}.",
        _ when answer.Reason == HomeUnavailableReason.Unreachable => question.Kind.Equals("presence", StringComparison.OrdinalIgnoreCase)
            ? "La casa no responde. Se desconoce si hay alguien."
            : "La casa no responde. No se conoce el valor.",
        _ => "La lectura no está disponible. Si el dispositivo es nuevo, un gestor debe clasificarlo.",
    };

    private static string KindInSpanish(string kind) => kind switch
    {
        "temperature" => "temperatura",
        "humidity" => "humedad",
        "presence" => "presencia",
        "light" => "luz",
        "state" => "estado",
        _ => kind,
    };

    private static string StateInSpanish(string value) => value switch
    {
        "on" => "encendido",
        "off" => "apagado",
        "home" => "en casa",
        "not_home" => "fuera de casa",
        "open" => "abierto",
        "closed" => "cerrado",
        _ => value,
    };

    private static string AgoInSpanish(TimeSpan age) => age.TotalMinutes < 1 ? "hace menos de un minuto"
        : age.TotalHours < 1 ? AgoInSpanish((int)age.TotalMinutes, "minuto")
        : age.TotalDays < 1 ? AgoInSpanish((int)age.TotalHours, "hora") : AgoInSpanish((int)age.TotalDays, "día");

    private static string AgoInSpanish(int count, string unit) =>
        string.Create(CultureInfo.InvariantCulture, $"hace {count} {unit}{(count == 1 ? "" : "s")}");

    internal static string Ago(TimeSpan age) => age.TotalMinutes < 1 ? "just now"
        : age.TotalHours < 1 ? Plural((int)age.TotalMinutes, "minute")
        : age.TotalDays < 1 ? Plural((int)age.TotalHours, "hour") : Plural((int)age.TotalDays, "day");

    private static string Plural(int count, string unit) => string.Create(CultureInfo.InvariantCulture, $"{count} {unit}{(count == 1 ? "" : "s")} ago");

    private static string Title(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
