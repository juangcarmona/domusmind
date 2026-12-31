using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Abstractions.Integrations.Telegram;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramDailyAgendaProducer(TelegramAudienceContext context, ITelegramPublicLinks links)
{
    public async Task<TelegramProducedAnswer> ProduceAsync(TelegramPublicationJobRecord job,
        TelegramExecutionRecord execution, AuthorizedTelegramRead authorization, CancellationToken ct)
    {
        if (job.Producer != "DailyAgenda" || execution.ScheduledLocalDate is null)
            throw new TelegramOperationException("publication_producer_invalid");
        // One that waited for the end of quiet hours tells the day on which it is sent.
        var date = DateOnly.FromDateTime(LocalTime.At(execution.SourceSentAtUtc, authorization.Scope.TimeZone));
        var projection = await context.ReadAsync(authorization, new("Agenda", date, date, false, false, null), ct);
        var label = "Trabajo: " + job.Name + " · DomusMind · Agenda diaria";
        var link = links.InboxCaptureUrl is { } url ? new Uri(new Uri(url), ".").AbsoluteUri : null;
        var text = TelegramAnswerText.RenderAgendaDay(projection);
        return new(TelegramAnswerText.Parts(label, text, link), "DailyAgenda");
    }
}
