using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>Tells the occurrence's responsible member about a missed window. This message is separate from publishing a result.</summary>
internal sealed class MissedTriggerNotices(
    PlatformDbContext db,
    IUserFamilyAccessReader access,
    IHouseholdReader households,
    TimeProvider clock,
    IChatPublications? chats = null)
{
    public async Task DeliverAsync(CancellationToken ct)
    {
        if (chats is null) return;

        var pending = await (from item in db.TriggerOccurrences.AsNoTracking()
            join trigger in db.WorkTriggers.AsNoTracking() on item.TriggerId equals trigger.Id
            where item.MissedNoticeHandledAt == null &&
                (item.Status == OccurrenceStatuses.DidNotRun && item.Cause == OccurrenceCauses.StartWindowPassed
                    || trigger.Job == TriggerJobs.RecurringAgenda &&
                    (item.Status == OccurrenceStatuses.DidNotRun || item.Delivery == OccurrenceDeliveries.Uncertain
                        || item.Delivery == OccurrenceDeliveries.Failed && item.DeliveryCause != "daily_limit"))
            orderby item.DueAt, item.Id
            select new MissedOccurrence(item.Id, item.HouseholdId, item.OwnerId, item.DueAt,
                trigger.Job == TriggerJobs.RecurringAgenda)).Take(32).ToListAsync(ct);
        foreach (var item in pending)
        {
            if (await db.TriggerOccurrences.AsNoTracking().AnyAsync(retry => retry.RetryOf == item.Id.Value, ct))
            {
                await MarkHandledAsync(item.Id, ct);
                continue;
            }

            var settings = await households.GetSettingsAsync(item.Household, ct);
            if (await access.GetFamilyIdForUserAsync(item.Owner, ct) != item.Household
                || await households.FindMemberByAccountAsync(item.Household, item.Owner, ct) is not { Role: "Adult" })
            {
                // The responsible user is no longer eligible. Never route the notice to a substitute.
                await MarkHandledAsync(item.Id, ct);
                continue;
            }

            if (item.Assignment && InQuietHours(clock.GetUtcNow(), settings?.TimeZoneId)) continue;

            var key = $"trigger-missed:{item.Id.Value:N}";
            // A previous scheduler pass may have committed the notice before its occurrence update.
            if (await chats.HasNoticeAsync(item.Household, key, ct))
            {
                await MarkHandledAsync(item.Id, ct);
                continue;
            }

            var text = NoticeText(item.DueAt, settings?.PrimaryLanguageCode, item.Assignment);
            // Chats also writes the same message ID for concurrent attempts.
            var result = await chats.PublishNoticeAsync(new AgentNotice(item.Household, item.Owner, "DomusMind", key, text), ct);
            if (result is NoticeOutcome.Delivered or NoticeOutcome.RecipientNotFound)
                await MarkHandledAsync(item.Id, ct);
        }
    }

    private Task<int> MarkHandledAsync(OccurrenceId id, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        return db.TriggerOccurrences.Where(item => item.Id == id && item.MissedNoticeHandledAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.MissedNoticeHandledAt, now), ct);
    }

    private static string NoticeText(DateTimeOffset dueAt, string? language, bool assignment)
    {
        var utc = dueAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", System.Globalization.CultureInfo.InvariantCulture);
        var spanish = language?.Split('-', '_')[0].Equals("es", StringComparison.OrdinalIgnoreCase) == true;
        if (assignment) return spanish
            ? $"No se pudo confirmar la publicación de la Agenda programada para {utc} en el grupo de Telegram."
            : $"The Telegram group delivery of the Agenda scheduled for {utc} could not be confirmed.";
        return spanish
            ? $"La ejecución programada para {utc} no se inició porque venció su plazo. DomusMind no pudo determinar por qué no se inició. Para reintentarla, abre Agentes → Automatizaciones y pulsa Reintentar en esa ejecución."
            : $"The run scheduled for {utc} did not start because its start window expired. DomusMind could not determine why it failed to start. To try again, open Agents → Automations and select Retry for that run.";
    }

    private static bool InQuietHours(DateTimeOffset now, string? zoneId)
    {
        if (!TriggerTiming.TryZone(zoneId, out var zone)) return true;
        var local = TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        return local >= new TimeOnly(22, 0) || local < new TimeOnly(8, 0);
    }

    private sealed record MissedOccurrence(OccurrenceId Id, Guid Household, Guid Owner, DateTimeOffset DueAt, bool Assignment);
}
