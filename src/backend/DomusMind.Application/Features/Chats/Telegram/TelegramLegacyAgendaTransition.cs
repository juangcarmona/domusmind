using System.Globalization;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public interface ITelegramAgendaSettingsFence
{
    Task<ITelegramAgendaSettingsTransaction> BeginAsync(TelegramPairingRecord pairing, Guid? legacyJobId,
        IReadOnlyList<Guid> managerIds, Guid[] bindingIds, CancellationToken ct);
}

public interface ITelegramAgendaSettingsTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}

public sealed class TelegramLegacyAgendaTransition(IDomusMindDbContext db)
{
    internal const string Multiple = "multiple_legacy_agenda_publications";
    internal const string InFlight = "legacy_agenda_delivery_in_progress";
    internal const string UnknownOccurrence = "legacy_agenda_occurrence_unknown";
    internal const string Replaced = "legacy_agenda_replaced";
    internal static readonly string[] Terminal = ["Confirmed", "Skipped", "Failed", "Uncertain", "Cancelled"];

    internal Task<List<TelegramPublicationJobRecord>> EnabledLegacyAsync(Guid pairingId, CancellationToken ct) =>
        db.Set<TelegramPublicationJobRecord>().AsNoTracking()
            .Where(item => item.PairingId == pairingId && !item.IsSharedAgendaSchedule && item.State == "Enabled")
            .OrderBy(item => item.Id).Take(2).ToListAsync(ct);

    internal static TelegramLegacyAgendaPublication Describe(TelegramPublicationJobRecord legacy, DateTime now) =>
        new(legacy.Id, legacy.Revision, legacy.Name, legacy.AtLocal.ToString("HH:mm", CultureInfo.InvariantCulture),
            legacy.TimeZoneId, TelegramPublicationTiming.Next(legacy, now));

    internal async Task<LegacyAgendaOccurrence> InspectSharedScheduleAsync(TelegramPublicationJobRecord job,
        string officialZone, bool replacing, CancellationToken ct)
    {
        if (job.TimeZoneId != officialZone) return await InspectAsync(job, officialZone, ct);
        if (replacing && await HasActiveExecutionAsync(job, ct)) return new(null, InFlight);
        return new(job.LocalDateFence, null);
    }

    internal async Task<LegacyAgendaOccurrence> InspectAsync(TelegramPublicationJobRecord legacy, string officialZone, CancellationToken ct)
    {
        if (legacy.Producer != "DailyAgenda" || !TelegramPublicationTiming.TryZone(officialZone, out var zone)
            || !TelegramPublicationTiming.TryZone(legacy.TimeZoneId, out var legacyZone))
            return new(null, UnknownOccurrence);

        var executions = db.Set<TelegramExecutionRecord>().AsNoTracking().Where(x => x.JobId == legacy.Id);
        if (await HasActiveExecutionAsync(legacy, executions, ct)) return new(null, InFlight);
        if (await executions.AnyAsync(x => x.ScheduledLocalDate == null, ct)
            || legacy.LastExecutionId is { } last && !await executions.AnyAsync(x => x.Id == last, ct))
            return new(null, UnknownOccurrence);

        if (string.Equals(officialZone, legacy.TimeZoneId, StringComparison.Ordinal))
        {
            var journalDate = await executions.MaxAsync(x => x.ScheduledLocalDate, ct);
            if (legacy.LocalDateFence is null && journalDate is null && legacy.LastExecutionId is not null)
                return new(null, UnknownOccurrence);
            return new(Later(legacy.LocalDateFence, journalDate), null);
        }

        // Retained occurrence instants carry their original meaning even after a schedule changes zones.
        var instants = await executions.Select(x => x.DueAtUtc).ToListAsync(ct);
        if (instants.Any(instant => instant is null)) return new(null, UnknownOccurrence);
        if (legacy.LocalDateFence is { } prior && !instants.Any(instant =>
                DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(instant!.Value, legacyZone!)) >= prior))
        {
            var initial = legacy.EnabledAtUtc is { } enabled
                ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(enabled, legacyZone!)).AddDays(-1)
                : (DateOnly?)null;
            if (initial is null || prior > initial || instants.Count != 0)
                return new(null, UnknownOccurrence);
        }
        var latestDate = instants.Max(instant =>
            (DateOnly?)DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(instant!.Value, zone!)));
        return new(latestDate, null);
    }

    internal Task<bool> HasActiveExecutionAsync(TelegramPublicationJobRecord job, CancellationToken ct) =>
        HasActiveExecutionAsync(job, db.Set<TelegramExecutionRecord>().AsNoTracking().Where(x => x.JobId == job.Id), ct);

    private async Task<bool> HasActiveExecutionAsync(TelegramPublicationJobRecord job,
        IQueryable<TelegramExecutionRecord> executions, CancellationToken ct) =>
        await executions.AnyAsync(x => !Terminal.Contains(x.State) || x.ClaimId != null, ct)
        || await db.Set<TelegramDeliveryPartRecord>().AsNoTracking().AnyAsync(part =>
            executions.Any(x => x.Id == part.ExecutionId) && part.State == "Sending", ct)
        || job.ActiveExecutionId is { } active && !await executions.AnyAsync(x => x.Id == active, ct);

    internal static DateOnly? Later(DateOnly? first, DateOnly? second) =>
        second is { } date && (first is null || date > first) ? date : first;
}

internal sealed record LegacyAgendaOccurrence(DateOnly? Fence, string? Block);
