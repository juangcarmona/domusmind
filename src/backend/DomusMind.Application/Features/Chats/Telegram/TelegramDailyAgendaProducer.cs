using DomusMind.Application.Abstractions.Integrations.Telegram;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramDailyAgendaProducer(TelegramAudienceContext context, ITelegramPublicLinks links)
{
    public async Task<TelegramProducedAnswer> ProduceAsync(TelegramPublicationJobRecord job,
        TelegramExecutionRecord execution, AuthorizedTelegramRead authorization, CancellationToken ct)
    {
        if (job.Producer != "DailyAgenda" || execution.ScheduledLocalDate is not { } date)
            throw new TelegramOperationException("publication_producer_invalid");
        var projection = await context.ReadAsync(authorization, new("Agenda", date, date, false, false, null), ct);
        var label = "Trabajo: " + job.Name + " · DomusMind · Agenda diaria";
        var link = links.InboxCaptureUrl is { } url ? new Uri(new Uri(url), ".").AbsoluteUri : null;
        return new(TelegramAnswerText.Parts(label, TelegramAnswerText.Render(projection), link), "DailyAgenda");
    }
}
