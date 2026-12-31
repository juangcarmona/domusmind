using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramSharedAgenda(IDomusMindDbContext db, IHouseholdReader household, TelegramAccess access)
{
    public const string Capabilities = "[\"Agenda\",\"Tasks\",\"Lists\",\"Areas\",\"Assets\"]";
    public static bool IsHouseholdReadScope(IReadOnlyCollection<string> capabilities) =>
        capabilities.Count == TelegramReadScope.HouseholdCapabilities.Length && TelegramReadScope.HouseholdCapabilities.All(capabilities.Contains);

    public Task<TelegramPairingRecord?> PairingAsync(Guid familyId, CancellationToken ct) =>
        db.Set<TelegramPairingRecord>().AsNoTracking()
            .SingleOrDefaultAsync(pairing => pairing.FamilyId == familyId && pairing.State != "Revoked", ct);

    public Task<TelegramReadGrantRecord?> GrantAsync(Guid pairingId, CancellationToken ct) =>
        db.Set<TelegramReadGrantRecord>().SingleOrDefaultAsync(grant => grant.PairingId == pairingId
            && grant.RevokedAtUtc == null, ct);

    public Task<TelegramPublicationJobRecord?> JobAsync(Guid pairingId, CancellationToken ct) =>
        db.Set<TelegramPublicationJobRecord>().SingleOrDefaultAsync(job => job.PairingId == pairingId, ct);

    public async Task<string?> TimeZoneAsync(Guid familyId, CancellationToken ct) =>
        (await household.GetSettingsAsync(familyId, ct))?.TimeZoneId;

    public async Task<QuietHours> QuietHoursAsync(Guid familyId, CancellationToken ct) =>
        (await household.GetSettingsAsync(familyId, ct))?.QuietHours ?? QuietHours.Default;

    /// <summary>True while the decision of a manager covers this group, this time zone and the models in use.</summary>
    public async Task<bool> IsCurrentAsync(TelegramReadGrantRecord grant, TelegramPairingRecord pairing, string? zone,
        TelegramReadDisclosures disclosure, CancellationToken ct)
    {
        if (disclosure.InboxCaptureUrl is null || !ConsentMatches(grant, pairing, zone, disclosure.Revision)) return false;
        try { return (await access.RequireManagerAsync(pairing.FamilyId, grant.AuthorizerUserId, ct)).IsManager; }
        catch (UnauthorizedAccessException) { return false; }
    }

    private static bool ConsentMatches(TelegramReadGrantRecord grant, TelegramPairingRecord pairing,
        string? zone, string disclosure) =>
        pairing.State == "Verified" && grant.PairingGeneration == pairing.Generation
        && grant.ReadTimeZone == zone && grant.DisclosedRouteRevision == disclosure
        && TelegramReadScope.Parse(grant) is { } scope && IsHouseholdReadScope(scope.Capabilities);
}

public interface ITelegramAgendaSettingsFence
{
    Task<ITelegramAgendaSettingsTransaction> BeginAsync(TelegramPairingRecord pairing,
        IReadOnlyList<Guid> managerIds, Guid[] bindingIds, CancellationToken ct);
}

public interface ITelegramAgendaSettingsTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}

/// <summary>Finds the last day that the daily summary already covered, so that changing its time zone never sends a day twice.</summary>
public sealed class TelegramAgendaOccurrences(IDomusMindDbContext db)
{
    internal const string InFlight = "agenda_delivery_in_progress";
    internal const string Unknown = "agenda_occurrence_unknown";
    private static readonly string[] Terminal = ["Confirmed", "Skipped", "Failed", "Uncertain", "Cancelled"];

    internal async Task<AgendaOccurrence> InspectAsync(TelegramPublicationJobRecord job, string householdZone, CancellationToken ct)
    {
        if (job.TimeZoneId == householdZone) return new(job.LocalDateFence, null);
        if (!TelegramPublicationTiming.TryZone(householdZone, out var zone) || !TelegramPublicationTiming.TryZone(job.TimeZoneId, out var previousZone))
            return new(null, Unknown);

        var executions = db.Set<TelegramExecutionRecord>().AsNoTracking().Where(x => x.JobId == job.Id);
        if (await HasActiveExecutionAsync(job, executions, ct)) return new(null, InFlight);
        if (await executions.AnyAsync(x => x.ScheduledLocalDate == null, ct)
            || job.LastExecutionId is { } last && !await executions.AnyAsync(x => x.Id == last, ct))
            return new(null, Unknown);

        // Retained occurrence instants carry their original meaning even after a schedule changes zones.
        var instants = await executions.Select(x => x.DueAtUtc).ToListAsync(ct);
        if (instants.Any(instant => instant is null)) return new(null, Unknown);
        if (job.LocalDateFence is { } prior && !instants.Any(instant =>
                DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(instant!.Value, previousZone!)) >= prior))
        {
            var initial = job.EnabledAtUtc is { } enabled
                ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(enabled, previousZone!)).AddDays(-1)
                : (DateOnly?)null;
            if (initial is null || prior > initial || instants.Count != 0) return new(null, Unknown);
        }
        return new(instants.Max(instant => (DateOnly?)DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(instant!.Value, zone!))), null);
    }

    private async Task<bool> HasActiveExecutionAsync(TelegramPublicationJobRecord job,
        IQueryable<TelegramExecutionRecord> executions, CancellationToken ct) =>
        await executions.AnyAsync(x => !Terminal.Contains(x.State) || x.ClaimId != null, ct)
        || await db.Set<TelegramDeliveryPartRecord>().AsNoTracking().AnyAsync(part =>
            executions.Any(x => x.Id == part.ExecutionId) && part.State == "Sending", ct)
        || job.ActiveExecutionId is { } active && !await executions.AnyAsync(x => x.Id == active, ct);
}

internal sealed record AgendaOccurrence(DateOnly? Fence, string? Block);
