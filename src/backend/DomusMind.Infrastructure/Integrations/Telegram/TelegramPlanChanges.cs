using DomusMind.Application.Abstractions.Calendar;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using static DomusMind.Application.Features.Chats.Telegram.TelegramFamilyIntent;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed record ChangePlan(string Title, DateOnly? OriginalDate, TimeOnly? OriginalTime,
    DateOnly? Date, TimeOnly? Time, bool SameTime, DateOnly? EndDate, TimeOnly? EndTime) : TelegramFamilyIntent("agenda.change");

internal sealed partial class TelegramShoppingActions
{
    private async Task<TelegramProducedAnswer> CorrectPlanChangeAsync(IDbContextTransaction tx, TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, ProposalBody body, Guid reference, string unavailable, CancellationToken ct)
    {
        var previous = await db.Set<TelegramShoppingProposal>().SingleOrDefaultAsync(x => x.OriginExecutionId == reference
            && x.DecisionExecutionId == null && x.ExpiresAtUtc > clock.GetUtcNow().UtcDateTime, ct);
        if (previous is null || !previous.BelongsTo(execution, current.Binding)
            || ReadOffer(previous) is not { Change: not null, Target: { } target })
            return FamilyReply(unavailable);
        var selected = await calendarPlans.FindAsync(execution.FamilyId, target.Id, ct);
        if (selected is null || selected.IsCancelled) return FamilyReply(unavailable);
        return await OfferPlanChangeAsync(tx, execution, current, body, ct, previous, selected);
    }

    private async Task<TelegramProducedAnswer?> ChoosePlanAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, TelegramShoppingProposal snapshot, ProposalBody body, string choice, CancellationToken ct)
    {
        if (body.Options is not { } options || choice.Length != 1 || choice[0] < '1' || choice[0] - '1' >= options.Length)
            return null;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var pending = await db.Set<TelegramShoppingProposal>().SingleAsync(x => x.Id == snapshot.Id, ct);
        if (!pending.BelongsTo(execution, current.Binding) || pending.DecisionExecutionId is not null
            || pending.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime) return null;
        var plan = await calendarPlans.FindAsync(execution.FamilyId, options[choice[0] - '1'], ct);
        if (plan is null || plan.IsCancelled)
        {
            await ConsumeOfferAsync(tx, execution, pending, ct);
            return FamilyReply(PlanText.In((await household.GetSettingsAsync(execution.FamilyId, ct))?.PrimaryLanguageCode).Unavailable);
        }
        return await OfferPlanChangeAsync(tx, execution, current, body with { Options = null }, ct, pending, plan);
    }

    private async Task<TelegramProducedAnswer> OfferPlanChangeAsync(IDbContextTransaction tx, TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, ProposalBody body, CancellationToken ct,
        TelegramShoppingProposal? previous = null, CalendarPlanRecord? selected = null, bool changed = false)
    {
        var change = body.Change!;
        var settings = await household.GetSettingsAsync(execution.FamilyId, ct);
        var words = PlanText.In(settings?.PrimaryLanguageCode);
        if (settings?.TimeZoneId is null) return FamilyReply(words.Unavailable);
        var members = await household.GetMembersAsync(execution.FamilyId, ct) ?? [];
        var actor = members.SingleOrDefault(x => x.Id == current.Binding.PersonId);
        if (actor is null) return FamilyReply(words.Unavailable);
        if (selected is null)
        {
            var plans = await calendarPlans.GetPlansAsync(execution.FamilyId, ct);
            var matches = plans.Where(plan => !plan.IsCancelled
                && plan.Title.Contains(change.Title.Trim(), StringComparison.OrdinalIgnoreCase)
                && (change.OriginalDate is null || plan.Date == change.OriginalDate)
                && (change.OriginalTime is null || plan.Time == change.OriginalTime)).ToArray();
            if (matches.Length == 0) return FamilyReply(words.Missing);
            if (matches.Length > ShoppingChoiceLimit) return FamilyReply(words.More);
            if (matches.Length > 1)
            {
                var (_, expiry) = await RecordOfferAsync(tx, execution, current, Guid.Empty,
                    body with { Options = matches.Select(x => x.Id).ToArray() }, ct);
                var lines = matches.Select((plan, index) => $"{index + 1}. {DescribePlan(plan, members, words)}");
                return FamilyReply(words.Which + "\n" + string.Join("\n", lines), expires: expiry,
                    buttons: [.. matches.Select((plan, index) => Option(execution, $"{index + 1}. {words.Schedule(plan.Date, plan.Time)}", $"{index + 1}")),
                        Option(execution, words.No, "x")]);
            }
            selected = matches[0];
        }

        if (!selected.MayChange(actor.Id, actor.Role))
            return FamilyReply(words.Adult);
        var people = members.Where(x => selected.ParticipantIds.Contains(x.Id)).ToArray();
        if (people.Length != selected.ParticipantIds.Count) return FamilyReply(words.Unavailable);
        var description = DescribePlan(selected, members, words);
        var question = string.Format(words.Cancel, description);
        string[] conflicts = [];
        if (change.Date is { } date)
        {
            var time = change.SameTime ? selected.Time : change.Time;
            if (selected.Time.HasValue != time.HasValue) return FamilyReply(words.Unavailable);
            if (change.EndDate is null && selected.EndDate is { } end)
            {
                if (time != selected.Time)
                {
                    var (_, expiry) = await RecordOfferAsync(tx, execution, current, Guid.Empty,
                        body with { Target = selected, NeedsEnd = true }, ct, previous);
                    return FamilyReply($"{description} → {words.Schedule(date, time)}\n{words.EndNeeded}", expires: expiry,
                        isTimePrompt: true, buttons: OpenLink(words.Agenda, AgendaLink(selected.Date)));
                }
                var span = end.DayNumber - selected.Date.DayNumber;
                if (date.DayNumber + span > DateOnly.MaxValue.DayNumber) return FamilyReply(words.Unavailable);
                change = change with { EndDate = date.AddDays(span), EndTime = selected.EndTime };
            }
            if (change.EndDate is { } last && (last < date || time.HasValue != change.EndTime.HasValue
                || last == date && change.EndTime <= time)) return FamilyReply(words.EndNeeded);
            question = string.Format(words.Move, description, words.Schedule(date, time, change.EndDate, change.EndTime));
            conflicts = await ConflictLinesAsync(selected, change, members, words, ct);
            if (conflicts.Length > 0) question += "\n" + string.Join("\n", conflicts);
        }
        if (changed) question = words.Changed + "\n" + question;
        if (ForOthers(selected, current)) question += "\n" + words.Deferred;
        if (execution.IsFamilyPolicyRequest) question += "\n" + words.Policy;
        var (_, expires) = await RecordOfferAsync(tx, execution, current, Guid.Empty,
            body with { Target = selected, ConflictLines = conflicts, NeedsEnd = false, ApprovesPolicy = execution.IsFamilyPolicyRequest,
                DisclosureRevision = execution.IsFamilyPolicyRequest ? TelegramShoppingAuthority.CurrentFamilyActionDisclosure : null },
            ct, previous);
        return FamilyReply(question, expires: expires,
            buttons: [Option(execution, execution.IsFamilyPolicyRequest ? words.Activate : words.Yes, "y"), Option(execution, words.No, "x")]);
    }

    private async Task<string[]> ConflictLinesAsync(CalendarPlanRecord plan, ChangePlan change,
        IReadOnlyList<HouseholdMember> members, PlanText words, CancellationToken ct)
    {
        if (change.Date is not { } date || (change.SameTime ? plan.Time : change.Time) is not { } start) return [];
        var candidates = await ConflictsAsync(plan, date, start, change.EndDate, change.EndTime, ct);
        var lines = new List<string>();
        var affected = members.Where(x => plan.ParticipantIds.Count == 0 || plan.ParticipantIds.Contains(x.Id)).ToArray();
        var busy = await FamilyPlanPlanning.SharedCalendarOverlapsAsync(calendars, household, plan.FamilyId,
            affected.Select(x => x.Id).ToArray(), date.ToDateTime(start), change.EndDate?.ToDateTime(change.EndTime!.Value), ct);
        foreach (var person in affected)
        {
            var matches = candidates.Where(x => x.ParticipantIds.Count == 0 || x.ParticipantIds.Contains(person.Id))
                .Select(x => DescribePlan(x, members, words))
                .Concat(busy.Where(x => x.ParticipantIds.Contains(person.Id)).Select(x =>
                    $"{words.Busy} · {words.Schedule(DateOnly.FromDateTime(x.Start), TimeOnly.FromDateTime(x.Start), DateOnly.FromDateTime(x.End), TimeOnly.FromDateTime(x.End))}"))
                .ToArray();
            if (matches.Length > 0) lines.Add($"{SingleLine(person.DisplayName)} · {words.Conflict} {string.Join("; ", matches)}");
        }
        return lines.ToArray();
    }

    private async Task<CalendarPlanRecord[]> ConflictsAsync(CalendarPlanRecord plan, DateOnly date, TimeOnly time,
        DateOnly? endDate, TimeOnly? endTime, CancellationToken ct)
    {
        var start = date.ToDateTime(time);
        var finish = endDate?.ToDateTime(endTime!.Value);
        var lastDay = endDate ?? date;
        var candidates = lastDay == DateOnly.MaxValue
            ? await calendarPlans.GetPlansAsync(plan.FamilyId, ct)
            : await calendarPlans.GetActivePlansOverlappingAsync(plan.FamilyId, date, lastDay.AddDays(1), ct);
        return candidates.Where(x => x.Id != plan.Id && !x.IsCancelled && x.Time is { } otherStart
            && (x.EndDate is { } otherDay && x.EndTime is { } otherEnd
                ? otherDay.ToDateTime(otherEnd) > start
                    && (finish is { } until ? x.Date.ToDateTime(otherStart) < until : x.Date.ToDateTime(otherStart) <= start)
                : finish is { } rangeEnd && x.Date.ToDateTime(otherStart) >= start && x.Date.ToDateTime(otherStart) < rangeEnd))
            .OrderBy(x => x.Date).ThenBy(x => x.Time).ToArray();
    }

    private static bool ForOthers(CalendarPlanRecord plan, AuthorizedTelegramShopping actor) =>
        plan.ParticipantIds.Count == 0 || plan.ParticipantIds.Any(id => id != actor.Binding.PersonId);

    private static string DescribePlan(CalendarPlanRecord plan, IReadOnlyList<HouseholdMember> members, PlanText words)
    {
        var names = members.Where(x => plan.ParticipantIds.Contains(x.Id)).Select(x => SingleLine(x.DisplayName));
        var participants = plan.ParticipantIds.Count == 0 ? words.Household : string.Join(", ", names);
        return $"«{SingleLine(plan.Title)}» · {words.Schedule(plan.Date, plan.Time, plan.EndDate, plan.EndTime)} ({participants})";
    }

    private async Task<TelegramProducedAnswer> ApplyPlanChangeAsync(AuthorizedTelegramShopping actor,
        TelegramShoppingProposal proposal, CalendarPlanRecord plan, ChangePlan change, long revision, CancellationToken ct)
    {
        var settings = await household.GetSettingsAsync(plan.FamilyId, ct);
        var words = PlanText.In(settings?.PrimaryLanguageCode);
        if (settings?.TimeZoneId is not { } zoneId || !TelegramPublicationTiming.TryZone(zoneId, out var zone))
            throw new CalendarException(CalendarErrorCode.InvalidInput, "Missing household time zone.");
        var now = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone!).DateTime;
        var date = change.Date ?? plan.Date;
        var time = change.SameTime ? plan.Time : change.Time;
        var members = await household.GetMembersAsync(plan.FamilyId, ct) ?? [];
        var description = DescribePlan(plan, members, words);
        var text = string.Format(words.Cancelled, description);
        if (change.Date is null)
            await calendarWriter.CancelPlanAsync(plan.Id, actor.Binding.UserId, ct);
        else
        {
            var endDate = change.EndDate;
            var endTime = change.EndTime;
            await calendarWriter.ReschedulePlanAsync(plan.Id, date, time, endDate, endTime, actor.Binding.UserId, ct);
            text = string.Format(words.Moved, description, words.Schedule(date, time, endDate, endTime));
            foreach (var minutes in plan.ReminderOffsets)
            {
                if (await planReminders.FindAsync(plan.FamilyId, plan.Id, minutes, ct) is { } reminder
                    && reminder.SentAt <= now && reminder.StartsAt > now
                    && !await db.Set<TelegramReminderRecord>().AnyAsync(x => x.FamilyId == plan.FamilyId
                        && x.PlanId == plan.Id && x.MinutesBefore == minutes && x.PlanStartsAt > reminder.StartsAt
                        && (x.State == "Confirmed" || x.State == "Uncertain" || x.State == "Sending"), ct))
                    await TelegramReminders.QueueMovedReminderAsync(db, actor.Pairing, reminder, clock.GetUtcNow().UtcDateTime, ct);
            }
        }
        // A queued notice reads the current Plan. Only the last change can announce that state.
        await db.Set<TelegramShoppingProposal>().Where(x => x.PairingId == actor.Pairing.Id
            && x.PairingGeneration == actor.Pairing.Generation && x.FamilyId == plan.FamilyId
            && x.PlanNoticeRevision != null && (x.ChangedPlanId == plan.Id || x.CreatedPlanId == plan.Id))
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.PlanNoticeRevision, (long?)null), ct);
        proposal.ChangedPlanId = plan.Id;
        if (ForOthers(plan, actor) && settings.QuietHours.Contains(TimeOnly.FromDateTime(now)))
        {
            proposal.PlanNoticeRevision = revision;
            return FamilyReply(words.Wait);
        }
        return FamilyReply(text, buttons: OpenLink(words.Agenda, AgendaLink(date)));
    }
}
