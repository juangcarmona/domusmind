using System.Globalization;
using System.Security.Cryptography;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>Publishes Plan and routine reminders in the family group (BR-REMINDER-DELIVERY).</summary>
public sealed class TelegramReminders(DomusMindDbContext db, IPlanReminderReader reminders, IHouseholdReader household, TelegramReadAuthority authority,
    TelegramStreamStore streams, TelegramProcessIdentity process, TelegramSendPacer pacer, ITelegramMessages messages,
    ITelegramPairingInvalidator invalidator, TimeProvider clock, ICalendarPlanReader plans, IRoutineReminderReader routines, IChatPublications? chats = null, ITelegramPublicLinks? links = null)
{
    // Plan offsets are strictly positive. A routine has one reminder per local date,
    // even if its start or reminder time changes after a successful send.
    private const int RoutineOffset = 0;
    // A Plan notice is a delivery receipt, never a scheduled reminder.
    private const int PlanNoticeOffset = -1;
    private const int MostRetries = 3;
    private static readonly TimeSpan RetryWindow = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan OnTime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ClaimLasts = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan Kept = TimeSpan.FromDays(400);

    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public async Task RunAsync(Guid pairingId, CancellationToken ct)
    {
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == pairingId && x.State == "Verified", ct);
        if (pairing is null) return;
        var settings = await household.GetSettingsAsync(pairing.FamilyId, ct);
        if (settings?.TimeZoneId is not { } zoneId || !TelegramPublicationTiming.TryZone(zoneId, out var zone)) return;

        await NotifyParticipantsAsync(pairing, zone!, settings, ct);
        await QueueAsync(pairing, zone!, ct);
        await CloseInterruptedAsync(pairing.Id, ct);
        if (chats is not null && !settings.QuietHours.Contains(TimeOnly.FromDateTime(Local(UtcNow, zone!))))
            await PublishNoticeReceiptsAsync(pairing, settings, ct);
        var pending = db.Set<TelegramReminderRecord>().AsNoTracking()
            .Where(x => x.PairingId == pairing.Id && x.State == "Pending" && (x.NextAttemptAtUtc == null || x.NextAttemptAtUtc <= UtcNow))
            .OrderBy(x => x.QueuedAtUtc).ThenBy(x => x.PlanStartsAt).Select(x => x.Id);
        var batch = await pending.Take(20).ToListAsync(ct);
        var deferred = 0;
        foreach (var id in batch)
            if (await SendAsync(id, zone!, settings, ct)) deferred++;

        // Fill the freed slots once, without retrying any other row in this sweep.
        if (deferred > 0 && batch.Count == 20)
        {
            var next = await pending.Where(id => !batch.Contains(id)).Take(deferred).ToListAsync(ct);
            foreach (var id in next) await SendAsync(id, zone!, settings, ct);
        }
    }

    // A group notice is tied to the confirmed offer, not to the start time of the Plan.
    // Claim it before sending so an uncertain Telegram receipt cannot cause a second send.
    private async Task NotifyParticipantsAsync(TelegramPairingRecord pairing, TimeZoneInfo zone,
        HouseholdSettings settings, CancellationToken ct)
    {
        var pending = await db.Set<TelegramShoppingProposal>().AsNoTracking()
            .Where(x => x.PairingId == pairing.Id && x.PairingGeneration == pairing.Generation
                && x.PlanNoticeRevision != null && (x.CreatedPlanId != null || x.ChangedPlanId != null))
            .OrderBy(x => x.ExpiresAtUtc).Take(20).ToListAsync(ct);
        foreach (var offer in pending)
        {
            var changed = offer.ChangedPlanId.HasValue;
            var plan = await plans.FindAsync(pairing.FamilyId, (offer.ChangedPlanId ?? offer.CreatedPlanId)!.Value, ct);
            // Private notices use the Plan itself as the origin. A group action uses a Telegram execution.
            var privateNotice = !offer.IsFamilyAction && offer.OriginExecutionId == offer.CreatedPlanId;
            var now = Local(UtcNow, zone);
            if (!privateNotice && offer.PlanNoticeRevision != pairing.FamilyActionConsentRevision || plan is null
                || !changed && (plan.IsCancelled || !privateNotice && plan.Date.ToDateTime(plan.Time ?? TimeOnly.MinValue) <= now))
            {
                await TakeNoticeAsync(offer, ct);
                continue;
            }
            if (settings.QuietHours.Contains(TimeOnly.FromDateTime(now)) || !changed && plan.Time is null) continue;
            var time = plan.Time ?? TimeOnly.MinValue;
            var members = await household.GetMembersAsync(pairing.FamilyId, ct) ?? [];
            var names = members.Where(m => plan.ParticipantIds.Contains(m.Id))
                .Select(m => TelegramAnswerText.SingleLine(m.DisplayName)).ToArray();
            if (names.Length != plan.ParticipantIds.Count) continue;
            using var pacing = await pacer.EnterAsync(pairing.BotId, pairing.ChatId, ct);
            if (await GrantAsync(pairing, ct) is not { } grant)
            {
                if (privateNotice)
                {
                    var skipped = await ClaimNoticeAsync(offer, plan.Date.ToDateTime(time), ct);
                    if (skipped is not null) await CloseAsync(skipped.Id, "Sending", "Skipped", "authorization_revoked", ct);
                }
                continue;
            }
            if (!privateNotice && grant.Pairing.FamilyActionConsentRevision != offer.PlanNoticeRevision ||
                privateNotice && !ChatPlanNotices.Matches(offer, ChatPlanNotices.Audience(grant.Pairing, grant.Grant)))
            {
                await TakeNoticeAsync(offer, ct);
                continue;
            }
            if (!grant.Scope.Allows("Agenda") || offer.IsFamilyAction &&
                !TelegramShoppingAuthority.ConsentIsCurrent(grant.Pairing, familyAction: true)) continue;
            var stream = await db.Set<TelegramStreamRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.BotId == pairing.BotId, ct);
            if (stream is null || !streams.Owns(stream, process.Id, pairing.EvidenceEpoch) || !stream.IsContinuous) return;
            now = Local(UtcNow, zone);
            if (settings.QuietHours.Contains(TimeOnly.FromDateTime(now))) return;
            if (changed)
            {
                if (await TakeNoticeAsync(offer, ct) == 0) continue;
                var changedTitle = TelegramAnswerText.SingleLine(plan.Title);
                var words = PlanText.In(settings.PrimaryLanguageCode);
                var people = names.Length == 0 ? words.Household : string.Join(", ", names);
                var description = $"«{changedTitle}» ({people})";
                var schedule = words.Schedule(plan.Date, plan.Time, plan.EndDate, plan.EndTime);
                var changedText = plan.IsCancelled ? string.Format(words.Cancelled, $"{description} · {schedule}")
                    : string.Format(words.Moved, description, schedule);
                var buttons = TelegramShoppingActions.OpenLink(words.Agenda, TelegramShoppingActions.AgendaLink(links, plan.Date));
                if (buttons is null) await messages.SendPlainAsync(pairing.ChatId, changedText, null, ct);
                else await messages.SendWithButtonsAsync(pairing.ChatId, changedText, null, buttons, ct);
                continue;
            }
            if (!privateNotice && plan.Date.ToDateTime(time) <= now) continue;
            var receipt = await ClaimNoticeAsync(offer, plan.Date.ToDateTime(time), ct);
            if (receipt is null) continue;
            var title = TelegramAnswerText.SingleLine(plan.Title);
            var text = TelegramReminderText.PlanNotice(title, names, plan.Date, time, settings);
            var result = await messages.SendPlainAsync(pairing.ChatId, text, null, ct);
            await RecordAsync(receipt, result, ct);
        }
    }

    private async Task<TelegramReminderRecord?> ClaimNoticeAsync(TelegramShoppingProposal offer, DateTime start, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await TakeNoticeAsync(offer, ct) == 0) return null;
        var receipt = new TelegramReminderRecord
        {
            Id = offer.Id, FamilyId = offer.FamilyId, PairingId = offer.PairingId, PlanId = offer.CreatedPlanId!.Value,
            MinutesBefore = PlanNoticeOffset, PlanStartsAt = start, QueuedAtUtc = UtcNow, ClaimedAtUtc = UtcNow,
            State = "Sending",
        };
        db.Add(receipt);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return receipt;
    }

    private async Task PublishNoticeReceiptsAsync(TelegramPairingRecord pairing, HouseholdSettings settings, CancellationToken ct)
    {
        if (await household.FindMemberByAccountAsync(pairing.FamilyId, pairing.ManagerUserId, ct) is not { IsManager: true }) return;
        var receipts = await db.Set<TelegramReminderRecord>().AsNoTracking()
            .Where(row => row.PairingId == pairing.Id && row.MinutesBefore == PlanNoticeOffset &&
                (row.State == "Failed" || row.State == "Uncertain" || row.State == "Confirmed" || row.State == "Skipped"))
            .OrderByDescending(row => row.QueuedAtUtc).ToListAsync(ct);
        foreach (var row in receipts)
        {
            var key = $"plan-notice:{row.Id:N}";
            if (await chats!.HasNoticeAsync(pairing.FamilyId, key, ct)) continue;
            await chats.PublishNoticeAsync(new(pairing.FamilyId, pairing.ManagerUserId, "DomusMind", key,
                TelegramReminderText.NoticeReceipt(row, settings)), ct);
        }
    }

    private Task<int> TakeNoticeAsync(TelegramShoppingProposal offer, CancellationToken ct) =>
        db.Set<TelegramShoppingProposal>().Where(x => x.Id == offer.Id && x.PlanNoticeRevision == offer.PlanNoticeRevision)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.PlanNoticeRevision, (long?)null), ct);

    /// <summary>Writes down what came due since the last time, once, together with how far it looked.</summary>
    private async Task QueueAsync(TelegramPairingRecord pairing, TimeZoneInfo zone, CancellationToken ct)
    {
        var now = UtcNow;
        var scan = await db.Set<TelegramReminderScanRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.FamilyId == pairing.FamilyId, ct);
        var due = new List<(PlanReminderOccurrence Reminder, DateTime Key)>();
        if (scan is not null)
        {
            var after = Local(scan.ScannedUntilUtc, zone);
            var until = Local(now, zone);
            due.AddRange((await reminders.GetDueAsync(pairing.FamilyId, after, until, ct)).Select(plan => (plan, plan.StartsAt)));
            var occurrences = await routines.GetDueAsync(pairing.FamilyId, after, until, ct);
            due.AddRange(occurrences.Select(item => (AsReminder(item), item.OriginalDate.ToDateTime(TimeOnly.MinValue))));
        }
        // While the group may not receive them, the mark stays, so that they are sent late if their activities have not started by then.
        if (due.Count > 0 && await GrantAsync(pairing, ct) is null) return;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var stream = await streams.LockAsync(pairing.BotId, ct);
        if (stream is null || !streams.Owns(stream, process.Id, pairing.EvidenceEpoch) || !stream.IsContinuous) return;
        foreach (var (reminder, key) in due)
        {
            // A second pass through the same clock reading is not a reschedule.
            var repeated = zone.IsAmbiguousTime(reminder.SentAt) && FirstInstant(reminder.SentAt, zone) <= scan!.ScannedUntilUtc;
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO telegram_reminders (id, family_id, pairing_id, plan_id, minutes_before, plan_starts_at, queued_at_utc, state, retry_count)
                VALUES ({Guid.NewGuid()}, {pairing.FamilyId}, {pairing.Id}, {reminder.PlanId}, {reminder.MinutesBefore}, CAST({key.ToString("s", CultureInfo.InvariantCulture)} AS timestamp), {now}, 'Pending', 0)
                ON CONFLICT (plan_id, minutes_before, plan_starts_at) DO UPDATE
                SET state = 'Pending', queued_at_utc = EXCLUDED.queued_at_utc, retry_count = 0,
                    next_attempt_at_utc = NULL, claimed_at_utc = NULL, reason = NULL
                WHERE telegram_reminders.minutes_before = {RoutineOffset}
                  AND NOT {repeated}
                  AND telegram_reminders.state IN ('Pending', 'Skipped')
                  AND telegram_reminders.queued_at_utc <= {scan!.ScannedUntilUtc}
                """, ct);
        }
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO telegram_reminder_scans (family_id, scanned_until_utc) VALUES ({pairing.FamilyId}, {now})
            ON CONFLICT (family_id) DO UPDATE SET scanned_until_utc = GREATEST(telegram_reminder_scans.scanned_until_utc, EXCLUDED.scanned_until_utc)
            """, ct);
        var today = Local(now, zone).Date;
        var expired = db.Set<TelegramReminderRecord>().Where(x => x.FamilyId == pairing.FamilyId && x.QueuedAtUtc < now - Kept);
        await expired.Where(x => x.MinutesBefore != RoutineOffset).ExecuteDeleteAsync(ct);

        // A routine's key still names its original day after a move. Keep the
        // delivery until the effective day has passed, even for long lead times.
        var candidates = await expired.Where(x => x.MinutesBefore == RoutineOffset && x.PlanStartsAt < today)
            .Select(x => new { x.Id, x.PlanId, x.PlanStartsAt }).ToListAsync(ct);
        if (candidates.Count > 0)
        {
            var moves = await routines.FutureMovesAsync(pairing.FamilyId, DateOnly.FromDateTime(today), ct);
            var remove = candidates.Where(row => !moves.Contains((row.PlanId, DateOnly.FromDateTime(row.PlanStartsAt))))
                .Select(row => row.Id).ToArray();
            if (remove.Length > 0) await expired.Where(x => remove.Contains(x.Id)).ExecuteDeleteAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    // A move can place the due time behind the scan cursor. Keep the same occurrence key as the normal sweep.
    internal static Task QueueMovedReminderAsync(DomusMindDbContext db, TelegramPairingRecord pairing,
        PlanReminderOccurrence reminder, DateTime now, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO telegram_reminders (id, family_id, pairing_id, plan_id, minutes_before, plan_starts_at, queued_at_utc, state, retry_count)
            VALUES ({Guid.NewGuid()}, {pairing.FamilyId}, {pairing.Id}, {reminder.PlanId}, {reminder.MinutesBefore}, CAST({reminder.StartsAt.ToString("s", CultureInfo.InvariantCulture)} AS timestamp), {now}, 'Pending', 0)
            ON CONFLICT (plan_id, minutes_before, plan_starts_at) DO NOTHING
            """, ct);

    private static PlanReminderOccurrence AsReminder(RoutineReminderOccurrence occurrence) =>
        new(occurrence.RoutineId, RoutineOffset, occurrence.AtItsOwnTime, occurrence.Name, occurrence.StartsAt,
            occurrence.HasTime, occurrence.SentAt, [.. occurrence.TargetMemberIds]);

    /// <summary>Returns true when a deferred reminder leaves room for another in this sweep.</summary>
    private async Task<bool> SendAsync(Guid id, TimeZoneInfo zone, HouseholdSettings settings, CancellationToken ct)
    {
        var row = await db.Set<TelegramReminderRecord>().AsNoTracking().SingleAsync(x => x.Id == id, ct);
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == row.PairingId && x.State == "Verified", ct);
        if (pairing is null) return false;
        using var pacing = await pacer.EnterAsync(pairing.BotId, pairing.ChatId, ct);

        // Fresh evidence of who is in the group, right before the claim.
        if (await GrantAsync(pairing, ct) is not { } grant || !grant.Scope.Allows("Agenda")) return false;
        var stream = await db.Set<TelegramStreamRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.BotId == pairing.BotId, ct);
        if (stream is null || !streams.Owns(stream, process.Id, pairing.EvidenceEpoch) || !stream.IsContinuous) return false;

        // Re-read the current projection after pacing, including skips, pauses and edits.
        var routine = row.MinutesBefore == RoutineOffset;
        var reminder = routine
            ? await routines.FindAsync(row.FamilyId, row.PlanId, DateOnly.FromDateTime(row.PlanStartsAt), ct) is { } occurrence
                ? AsReminder(occurrence) : null
            : await reminders.FindAsync(row.FamilyId, row.PlanId, row.MinutesBefore, ct);
        var current = await household.GetSettingsAsync(row.FamilyId, ct);
        if (current is null) return false;
        var utc = UtcNow;
        var now = Local(utc, zone);
        // The next scan at the new due time reopens the same unsent key.
        // Leave the pending batch free for other reminders in the meantime.
        if (routine && reminder?.SentAt > now)
        {
            await CloseAsync(id, "Pending", "Skipped", "routine_postponed", ct);
            return true;
        }
        string? stop = null;
        if (reminder is null || (!routine && reminder.StartsAt != row.PlanStartsAt))
            stop = routine ? "routine_changed" : "plan_changed";
        else if (routine && !reminder.HasTime ? reminder.StartsAt.Date < now.Date : HasStarted(reminder.StartsAt, zone, utc, now))
            stop = routine ? "routine_started" : "plan_started";
        else if (row.RetryCount > 0 && UtcNow > row.QueuedAtUtc + RetryWindow)
            stop = "retry_window_passed";
        if (stop is not null) { await CloseAsync(id, "Pending", "Skipped", stop, ct); return false; }
        if (current.QuietHours.Contains(TimeOnly.FromDateTime(now)) &&
            (!reminder!.AtItsOwnTime || !AtRequestedTime(reminder.SentAt, zone, utc))) return true;

        var claimed = await db.Set<TelegramReminderRecord>().Where(x => x.Id == id && x.State == "Pending" && x.RetryCount == row.RetryCount)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, "Sending").SetProperty(x => x.ClaimedAtUtc, UtcNow), ct);
        if (claimed == 0) return false;

        var names = (await household.GetMembersAsync(row.FamilyId, ct) ?? []).Where(person => reminder!.ParticipantIds.Contains(person.Id))
            .Select(person => person.DisplayName).Order(StringComparer.CurrentCulture).ToArray();
        var late = now > reminder!.SentAt + OnTime || (routine && zone.IsInvalidTime(reminder.SentAt));
        var text = TelegramReminderText.Write(reminder, names, now, late, settings.PrimaryLanguageCode);
        await RecordAsync(row, await messages.SendPlainAsync(pairing.ChatId, text, null, ct), ct);
        return false;
    }

    private static bool HasStarted(DateTime startsAt, TimeZoneInfo zone, DateTime utc, DateTime now) =>
        startsAt <= now || (zone.IsAmbiguousTime(startsAt) && FirstInstant(startsAt, zone) <= utc);

    private static DateTime? FirstInstant(DateTime local, TimeZoneInfo zone) =>
        LocalTime.ToUtc(DateOnly.FromDateTime(local), TimeOnly.FromDateTime(local), zone);

    private static bool AtRequestedTime(DateTime local, TimeZoneInfo zone, DateTime utc) =>
        FirstInstant(local, zone) is { } due && utc >= due && utc < due.AddMinutes(1);

    private async Task RecordAsync(TelegramReminderRecord row, TelegramSendResult outcome, CancellationToken ct)
    {
        if (outcome is { Outcome: "Rejected", Retryable: true, PausePairing: false } && row.MinutesBefore != PlanNoticeOffset && row.RetryCount < MostRetries)
        {
            var next = UtcNow + TelegramPublicationTiming.RetryDelay(row.RetryCount + 1, outcome.RetryAfterSeconds, RandomNumberGenerator.GetInt32(1001));
            await db.Set<TelegramReminderRecord>().Where(x => x.Id == row.Id && x.State == "Sending").ExecuteUpdateAsync(set => set
                .SetProperty(x => x.State, "Pending").SetProperty(x => x.RetryCount, x => x.RetryCount + 1).SetProperty(x => x.NextAttemptAtUtc, next), ct);
            return;
        }

        // An uncertain one may have arrived, so it is never sent again.
        var state = outcome.Outcome switch { "Confirmed" => "Confirmed", "Rejected" => "Failed", _ => "Uncertain" };
        await db.Set<TelegramReminderRecord>().Where(x => x.Id == row.Id && x.State == "Sending").ExecuteUpdateAsync(set => set
            .SetProperty(x => x.State, state).SetProperty(x => x.Reason, outcome.Reason)
            .SetProperty(x => x.MessageId, state == "Confirmed" ? outcome.MessageId : null), ct);
        if (outcome.PausePairing) await invalidator.PauseAsync(row.PairingId, outcome.Reason, ct);
    }

    private Task<int> CloseInterruptedAsync(Guid pairingId, CancellationToken ct) => db.Set<TelegramReminderRecord>()
        .Where(x => x.PairingId == pairingId && x.State == "Sending" && x.ClaimedAtUtc < UtcNow - ClaimLasts)
        .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, "Uncertain").SetProperty(x => x.Reason, "processing_interrupted"), ct);

    private Task<int> CloseAsync(Guid id, string from, string state, string reason, CancellationToken ct) => db.Set<TelegramReminderRecord>()
        .Where(x => x.Id == id && x.State == from).ExecuteUpdateAsync(set => set.SetProperty(x => x.State, state).SetProperty(x => x.Reason, reason), ct);

    /// <summary>The permission that a manager gave to show the Agenda in this group, checked again with Telegram.</summary>
    private async Task<AuthorizedTelegramRead?> GrantAsync(TelegramPairingRecord pairing, CancellationToken ct)
    {
        var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking()
            .Where(x => x.PairingId == pairing.Id && x.RevokedAtUtc == null)
            .OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        return grants.FirstOrDefault(grant => TelegramReadScope.Parse(grant)?.Allows("Agenda") == true) is { } agenda
            ? await authority.AuthorizeAsync(agenda.Id, null, ct) : null;
    }

    private static DateTime Local(DateTime utc, TimeZoneInfo zone) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone), DateTimeKind.Unspecified);
}
