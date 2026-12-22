using DomusMind.Application.Features.Chats.Telegram;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramOwlAgenda(TelegramAnswerProducer producer,
    TimeProvider clock, ITelegramOwlCoordinator? owl = null)
{
    public async Task<TelegramProducedAnswer?> TryReadAsync(TelegramExecutionRecord row,
        AuthorizedTelegramRead access, string original, CancellationToken ct)
    {
        if (owl is null || row.BindingId is null || !access.Scope.Allows("Agenda")) return null;
        var prefix = "@" + access.Pairing.BotUsername + " ";
        if (!original.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var question = TelegramQuestion.Parse(original, access.Scope.TimeZone, clock.GetUtcNow());
        if (question.Capability != "Agenda" || question.IsAction || question.NeedsInference || question.RequestsHerd
            || question.From != question.To) return null;
        var civilDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(row.SourceSentAtUtc, access.Scope.TimeZone));
        var turn = await owl.TurnAsync(TelegramOwlSubject.From(row), row.Id, original[prefix.Length..], civilDay,
            ["agenda.read"], null, null, ct);
        if (turn?.Intent is not TelegramFamilyIntent.ReadAgenda agenda || agenda.Date != question.From) return null;
        var answer = await producer.ProduceAsync(access, original, ct);
        return answer with { Owl = new(turn.Id, row.ReceivedAtUtc, "read") };
    }
}
