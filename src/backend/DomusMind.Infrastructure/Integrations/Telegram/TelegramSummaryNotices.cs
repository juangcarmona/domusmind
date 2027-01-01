using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>Tells the manager who turned the daily summary on that it did not run or that it stopped, in their notices in Chats.</summary>
public sealed class TelegramSummaryNotices(DomusMindDbContext db, IHouseholdReader household, TimeProvider clock, IChatPublications? chats = null)
{
    public async Task DeliverAsync(CancellationToken ct)
    {
        if (chats is null) return;
        var now = clock.GetUtcNow().UtcDateTime;
        var jobs = await db.Set<TelegramPublicationJobRecord>().AsNoTracking()
            .Where(job => job.AuthorizedByUserId != null && (job.State == "Enabled" && job.LastExecutionId != null || job.State == "Paused"))
            .OrderBy(job => job.Id).Take(100).ToListAsync(ct);
        foreach (var job in jobs)
        {
            var last = job.LastExecutionId is { } id
                ? await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(row => row.Id == id && row.JobId == job.Id, ct) : null;
            var stopped = job.State == "Paused" && job.Reason is not ("manager_paused" or "grant_unavailable");
            // An older one is not news. It also keeps a new version from telling what happened before it.
            var missed = job.State == "Enabled" && last is not null && RetryTelegramSummary.DidNotRun(last) && last.ReceivedAtUtc > now.AddDays(-1);
            if (!stopped && !missed) continue;

            // Only the person responsible is told, and never in quiet hours.
            var settings = await household.GetSettingsAsync(job.FamilyId, ct);
            if (await household.FindMemberByAccountAsync(job.FamilyId, job.AuthorizedByUserId!.Value, ct) is not { IsManager: true }
                || !TelegramPublicationTiming.TryZone(job.TimeZoneId, out var zone)
                || (settings?.QuietHours ?? QuietHours.Default).Contains(TimeOnly.FromDateTime(LocalTime.At(now, zone!)))) continue;

            var key = stopped ? $"summary-stopped:{job.Id:N}:{job.Revision}" : $"summary-missed:{last!.Id:N}";
            if (await chats.HasNoticeAsync(job.FamilyId, key, ct)) continue;
            var quiet = settings?.QuietHours ?? QuietHours.Default;
            var spanish = settings?.PrimaryLanguageCode?.StartsWith("es", StringComparison.OrdinalIgnoreCase) == true;
            await chats.PublishNoticeAsync(new(job.FamilyId, job.AuthorizedByUserId.Value, "DomusMind", key, stopped ? Stopped(job.Reason, spanish)
                : Missed(last!.Reason, RetryTelegramSummary.IsPossible(job, last, quiet, now), spanish)), ct);
        }
    }

    private static string Missed(string? reason, bool canRetry, bool spanish)
    {
        var cause = (reason, spanish) switch
        {
            ("occurrence_expired" or "process_restarted" or "processing_interrupted" or "payload_expired" or "invocation_expired", true) => "DomusMind no estaba disponible a su hora.",
            ("occurrence_expired" or "process_restarted" or "processing_interrupted" or "payload_expired" or "invocation_expired", false) => "DomusMind was not available at its time.",
            ("authorization_unavailable" or "authorization_revoked", true) => "No se pudo comprobar quién está en el grupo.",
            ("authorization_unavailable" or "authorization_revoked", false) => "It was not possible to check who is in the group.",
            ("rate_limited" or "request_rejected" or "bot_access_denied", true) => "Telegram no lo aceptó.",
            ("rate_limited" or "request_rejected" or "bot_access_denied", false) => "Telegram did not accept it.",
            ("nonexistent_local_time", true) => "Esa hora no existe hoy por el cambio de hora.",
            ("nonexistent_local_time", false) => "That time does not exist today because the clock changed.",
            ("quiet_hours", true) => "Empezaron las horas de silencio.",
            ("quiet_hours", false) => "Quiet hours started.",
            (_, true) => "No se conoce la causa.",
            _ => "The cause is not known.",
        };
        return (spanish ? "El resumen diario de la Agenda no se envió al grupo de Telegram. " : "The daily Agenda summary was not sent to the Telegram group. ") + cause
            + (canRetry ? spanish ? " Puedes enviarlo hoy: abre Ajustes de la familia → Telegram y pulsa Enviar ahora." : " You can send it today: open Family settings → Telegram and select Send now." : "");
    }

    private static string Stopped(string? reason, bool spanish)
    {
        var cause = (reason, spanish) switch
        {
            ("disclosures_changed", true) => "Ha cambiado el modelo que usa el bot.",
            ("disclosures_changed", false) => "The model that the bot uses changed.",
            ("audience_unverified", true) => "Hay que comprobar otra vez quién está en el grupo.",
            ("audience_unverified", false) => "Somebody has to check again who is in the group.",
            (_, true) => "Hay que revisar los permisos del grupo.",
            _ => "The permissions of the group need a review.",
        };
        return spanish ? $"El resumen diario de la Agenda se ha parado. {cause} Abre Ajustes de la familia → Telegram para volver a activarlo."
            : $"The daily Agenda summary has stopped. {cause} Open Family settings → Telegram to turn it on again.";
    }
}
