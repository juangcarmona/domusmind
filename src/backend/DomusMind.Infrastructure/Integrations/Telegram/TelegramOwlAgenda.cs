using DomusMind.Application.Features.Chats.Telegram;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramOwlAgenda(TelegramAnswerProducer producer, ITelegramOwlCoordinator? owl = null)
{
    public async Task<TelegramProducedAnswer?> TryReadAsync(TelegramExecutionRecord row,
        AuthorizedTelegramRead access, string original, CancellationToken ct)
    {
        if (owl is null || row.BindingId is null || !access.Scope.Allows("Agenda")) return null;
        var prefix = "@" + access.Pairing.BotUsername + " ";
        if (!original.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var sentAt = new DateTimeOffset(row.SourceSentAtUtc, TimeSpan.Zero);
        var question = TelegramQuestion.Parse(original, access.Scope.TimeZone, sentAt);
        if (question.Capability != "Agenda" || question.IsAction || question.NeedsInference || question.RequestsHerd
            || question.From != question.To) return null;
        var civilDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(sentAt, access.Scope.TimeZone).DateTime);
        var turn = await owl.TurnAsync(TelegramOwlSubject.From(row), row.Id, original[prefix.Length..], civilDay,
            ["agenda.read"], null, null, ct);
        if (turn is not { Status: "proposed", Intent: TelegramFamilyIntent.ReadAgenda agenda } || agenda.Date != question.From)
            return new(["No he podido consultar la Agenda del hogar. Inténtalo de nuevo en unos instantes."],
                "Owl · Agenda no disponible");
        var answer = await producer.ProduceAsync(access, original, question, ct);
        return answer with { Owl = new(turn.Id, row.ReceivedAtUtc, "read") };
    }
}
