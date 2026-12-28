using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramOwlAgenda(TelegramAnswerProducer producer, ITelegramOwlCoordinator? owl = null,
    IHouseholdProposalAdmission? householdAgents = null)
{
    public async Task<TelegramProducedAnswer?> TryReadAsync(TelegramExecutionRecord row,
        AuthorizedTelegramRead access, string original, CancellationToken ct)
    {
        if (row.BindingId is null || !access.Scope.Allows("Agenda")) return null;
        var prefix = "@" + access.Pairing.BotUsername + " ";
        if (!original.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var sentAt = new DateTimeOffset(row.SourceSentAtUtc, TimeSpan.Zero);
        var question = TelegramQuestion.Parse(original, access.Scope.TimeZone, sentAt);
        if (question.Capability != "Agenda" || question.IsAction || question.NeedsInference || question.RequestsHerd
            || question.From != question.To) return null;

        var turn = await TryCoordinateAsync(row, access, original[prefix.Length..], sentAt, ct);
        // The authorized direct projection uses the admitted day even when Owl is stopped or unavailable.
        var answer = await producer.ProduceAsync(access, original, question, ct);
        if (turn is not { Status: "proposed", Intent: TelegramFamilyIntent.ReadAgenda agenda } || agenda.Date != question.From
            || householdAgents is not null && !await householdAgents.IsOpenAsync(row.FamilyId, ct))
            return answer;

        return answer with { Owl = new(turn.Id, row.ReceivedAtUtc, "read") };
    }

    private async Task<TelegramOwlTurn?> TryCoordinateAsync(TelegramExecutionRecord row, AuthorizedTelegramRead access,
        string text, DateTimeOffset sentAt, CancellationToken ct)
    {
        if (owl is null || householdAgents is not null && !await householdAgents.IsOpenAsync(row.FamilyId, ct)) return null;
        var civilDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(sentAt, access.Scope.TimeZone).DateTime);
        try
        {
            return await owl.TurnAsync(TelegramOwlSubject.From(row), row.Id, text, civilDay, ["agenda.read"], null, null, ct);
        }
        catch (Exception error) when (error is HttpRequestException or IOException or TimeoutException ||
            error is OperationCanceledException && !ct.IsCancellationRequested)
        {
            return null;
        }
    }
}
