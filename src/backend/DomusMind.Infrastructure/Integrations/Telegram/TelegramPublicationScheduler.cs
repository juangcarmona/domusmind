using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

// External audience evidence is obtained before the short stream/job fence transaction.
public sealed class TelegramPublicationScheduler(DomusMindDbContext db, TelegramStreamStore streams,
    TelegramProcessIdentity process, TelegramPublicationPolicy policy, TelegramExecutionFinalizer finalizer, TelegramSharedAgenda agenda, TimeProvider clock)
{
    public async Task<Guid?> ScheduleAsync(Guid id, CancellationToken ct)
    {
        var expected = await db.Set<TelegramPublicationJobRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        if (expected is null) return null;
        await db.Set<TelegramPublicationJobRecord>().Where(x => x.Id == id && x.Revision == expected.Revision)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastScanAtUtc, now), ct);
        if (await policy.InvalidationReasonAsync(expected, ct) is { } invalid)
        {
            var changed = await db.Set<TelegramPublicationJobRecord>().Where(x => x.Id == id && x.State == "Enabled" && x.Revision == expected.Revision)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Paused").SetProperty(x => x.Reason, invalid)
                    .SetProperty(x => x.EnabledRevision, (long?)null).SetProperty(x => x.Revision, x => x.Revision + 1), ct);
            if (changed == 1 && expected.ActiveExecutionId is { } interrupted)
                await finalizer.CloseAsync(interrupted, "Skipped", invalid, ct);
            return null;
        }
        var quiet = await agenda.QuietHoursAsync(expected.FamilyId, ct);
        if (TelegramPublicationTiming.Due(expected, quiet, now) is not { } slot) return null;
        var pair = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == expected.PairingId, ct);
        if (pair is null || pair.State != "Verified") return null;
        var streamEvidence = await db.Set<TelegramStreamRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.BotId == pair.BotId, ct);
        if (streamEvidence is null || !streams.Owns(streamEvidence, process.Id, pair.EvidenceEpoch)
            || !streamEvidence.IsContinuous || streamEvidence.LastPollAtUtc < now.AddSeconds(-60)) return null;
        var authorized = slot.SkipReason is null ? await policy.AuthorizeAsync(expected, ct) : null;
        var reason = slot.SkipReason ?? (authorized is null ? "authorization_unavailable" : null);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var stream = await streams.LockAsync(pair.BotId, ct);
        if (!streams.Owns(stream, process.Id, pair.EvidenceEpoch) || !stream.IsContinuous
            || stream.LastPollAtUtc < clock.GetUtcNow().UtcDateTime.AddSeconds(-60)) return null;
        var job = await db.Set<TelegramPublicationJobRecord>().FromSqlInterpolated(
            $"SELECT * FROM telegram_publication_jobs WHERE id = {id} FOR UPDATE").SingleAsync(ct);
        if (job.Revision != expected.Revision || TelegramPublicationTiming.Due(job, quiet, clock.GetUtcNow().UtcDateTime) is not { } current
            || current.Date != slot.Date || current.Time != slot.Time) return null;
        if (job.ActiveExecutionId is { } active && await db.Set<TelegramExecutionRecord>().AnyAsync(x => x.Id == active
            && !TelegramExecutionFinalizer.Terminal.Contains(x.State), ct)) return null;
        // Re-evaluate time policy after potentially slow external authorization.
        reason = current.SkipReason ?? reason;
        var row = new TelegramExecutionRecord { Id = Guid.NewGuid(), FamilyId = job.FamilyId, PairingId = job.PairingId,
            BotId = pair.BotId, ChatId = pair.ChatId, ProcessOwnerId = process.Id, GrantId = job.GrantId,
            PairingGeneration = job.PairingGeneration, GrantRevision = job.GrantRevision, StreamEpoch = stream.Epoch,
            JobId = job.Id, JobRevision = job.Revision, ScheduledLocalDate = slot.Date, ScheduledLocalTime = slot.Time,
            DueAtUtc = slot.DueAtUtc, SourceSentAtUtc = slot.SendAtUtc ?? now, ReceivedAtUtc = now, BodyExpiresAtUtc = now.AddHours(24),
            State = reason is null ? "Accepted" : "Skipped", Reason = reason };
        if (reason is null && (!await policy.IsCurrentAsync(row, ct) || authorized is null)) return null;
        db.Set<TelegramExecutionRecord>().Add(row);
        job.LocalDateFence = slot.Date; job.LastScanAtUtc = now; job.LastExecutionId = row.Id;
        job.ActiveExecutionId = reason is null ? row.Id : null;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return row.Id;
    }
}
