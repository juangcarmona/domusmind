using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Text.Json.Nodes;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Calendar;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Persistence;

namespace DomusMind.Modules.Platform.Requests;

internal sealed record PlanView(string Status, bool CanConfirm, string? Date = null, string? Name = null, bool NotifyGroup = false, bool GroupUnavailable = false, Guid? ReplacesPendingPlan = null);

internal sealed class ChatPlans(IHouseholdReader members, WorkQueue queue, TimeProvider clock,
    ICalendarPlanReader? plans = null, ICalendarWriter? writer = null, IChatPlanNotices? notices = null)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    internal sealed record Receipt(PlanView View, string Answer = "", ChatPlanOffer? Pending = null,
        Guid[]? Participants = null, DateTimeOffset? Expires = null, PlanAudience? Audience = null)
    {
        public Receipt Close(string status) => new(View with { Status = status, CanConfirm = false }, Answer);
    }

    internal static Receipt? ReceiptOf(string? outcome) =>
        outcome is null ? null : JsonNode.Parse(outcome)?["plan"]?.Deserialize<Receipt>(Json);

    internal static string Result(string outcome, Receipt receipt)
    {
        var result = JsonNode.Parse(outcome)!.AsObject();
        result["plan"] = JsonSerializer.SerializeToNode(receipt, Json);
        result["answer"] = string.IsNullOrEmpty(receipt.Answer) ? receipt.View.Status : receipt.Answer;
        return result.ToJsonString();
    }

    internal async Task<Receipt> PrepareAsync(WorkItem item, Guid family, Guid owner, ChatPlanOffer input, CancellationToken ct)
    {
        if (plans is null || writer is null || await members.FindMemberByAccountAsync(family, owner, ct) is not { } actor)
            return new(new("unavailable", false));
        if (input.Date == default || input.Time is not { } time || time.Ticks % TimeSpan.TicksPerMinute != 0 ||
            !ShoppingChanges.BoundedText(input.Title, 800) || input.Title.Trim().Length > 200 ||
            input.Participants?.Any(name => !ShoppingChanges.BoundedText(name, 160)) == true)
            return new(new("invalid", false));

        var current = AgentRequestPayload.TextOf(item.Payload);
        if (!HasExplicitTime(current, time)) return new(new("time", false));
        var terms = (input.Participants ?? []).Prepend(input.Title);
        var missing = terms.Where(value => !current.Contains(value.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
        if (missing.Length > 0)
        {
            var questions = await queue.ReadEarlierQuestionsAsync(family, owner,
                AgentRequestPayload.ConversationIdOf(item.Payload)!.Value, item.Id, ct);
            if (missing.Any(value => !questions.Any(question => question.Contains(value.Trim(), StringComparison.OrdinalIgnoreCase))))
                return new(new("invalid", false));
        }

        var plan = new ChatPlanOffer(input.Title.Trim(), input.Date, time, input.Participants);
        var (people, error, name) = await FamilyPlanPlanning.ResolveParticipantsAsync(members, family, actor.Id, plan.Participants, ct);
        if (error is not null) return new(new(error, false, Name: name));
        var overlaps = await FamilyPlanPlanning.OverlapsAsync(plans, family, people, plan.Date, plan.Time!.Value, ct);
        var others = people.Any(person => person.Id != actor.Id);
        var group = others && notices is not null ? await notices.GroupAsync(family, ct) : null;
        if (input.ReplacesPendingPlan is { } reference)
        {
            var conversation = AgentRequestPayload.ConversationIdOf(item.Payload)!.Value;
            var previous = await queue.PendingPlanAsync(family, owner, conversation, reference, ct);
            var prior = ReceiptOf(previous?.Outcome);
            if (prior?.Expires > clock.GetUtcNow() && previous is not null)
                await queue.SaveChatDecisionAsync(previous.Id, Result(previous.Outcome!, prior.Close("cancelled")), ct);
            else
                return new(new("changed", false));
        }
        var date = plan.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var answer = Preview(plan, date, people, overlaps);
        return new(new("confirm", true, date, NotifyGroup: group is not null, GroupUnavailable: others && group is null, ReplacesPendingPlan: input.ReplacesPendingPlan), answer, plan,
            [.. people.Select(person => person.Id)],
            clock.GetUtcNow().Add(FamilyPlanPlanning.OfferLifetime), group);
    }

    // Only the member's current message can establish the time. A bare hour or a date alone is ambiguous.
    private static bool HasExplicitTime(string text, TimeOnly proposed)
    {
        var times = Regex.Matches(text, @"(?<![\d:])(?<hour>[01]?[0-9]|2[0-3])(?::(?<minute>[0-5][0-9]))?\s*(?<period>am|pm)?(?![\d:])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var stated = new HashSet<TimeOnly>();
        foreach (Match match in times)
        {
            var hour = int.Parse(match.Groups["hour"].Value, CultureInfo.InvariantCulture);
            var minute = match.Groups["minute"];
            var period = match.Groups["period"].Value;
            if (period.Length > 0)
            {
                if (hour is < 1 or > 12) return false;
                hour = hour % 12 + (period.Equals("pm", StringComparison.OrdinalIgnoreCase) ? 12 : 0);
            }
            else if (!minute.Success || hour is >= 1 and <= 12 && match.Groups["hour"].Length == 1) continue;
            stated.Add(new TimeOnly(hour, minute.Success ? int.Parse(minute.Value, CultureInfo.InvariantCulture) : 0));
        }
        return stated.Count == 1 && stated.Contains(proposed);
    }

    internal async Task<Receipt> ConfirmAsync(Guid family, Guid owner, Receipt offer, CancellationToken ct)
    {
        var plan = offer.Pending!;
        var actor = await members.FindMemberByAccountAsync(family, owner, ct);
        if (actor is null || plans is null || writer is null) return offer.Close("unavailable");
        var (people, error, _) = await FamilyPlanPlanning.ResolveParticipantsAsync(members, family, actor.Id, plan.Participants, ct);
        if (error is not null || !people.Select(person => person.Id).SequenceEqual(offer.Participants!))
            return offer.Close("changed");
        var overlaps = await FamilyPlanPlanning.OverlapsAsync(plans, family, people, plan.Date, plan.Time!.Value, ct);
        if (offer.View.NotifyGroup && (offer.Audience is null || notices is null ||
            await notices.GroupAsync(family, ct) != offer.Audience))
            return offer.Close("changed");
        if (offer.Expires <= clock.GetUtcNow()) return offer.Close("expired");
        var created = await FamilyPlanPlanning.ScheduleAsync(writer, family, owner, plan.Title, plan.Date, plan.Time!.Value, offer.Participants!, ct);
        if (offer.Audience is { } target)
            await notices!.QueueAsync(family, target, created.CalendarEventId, ct);
        return offer.Close("created") with { Answer = Preview(plan, offer.View.Date!, people, overlaps) };
    }

    private static string Preview(ChatPlanOffer plan, string date, HouseholdMember[] people, CalendarPlanRecord[] overlaps) =>
        $"{plan.Title} · {date} · {FamilyPlanPlanning.FormatClock(plan.Time!.Value)}\n" +
        string.Join("\n", people.Select(person =>
        {
            var conflicts = overlaps.Where(other => other.ParticipantIds.Count == 0 || other.ParticipantIds.Contains(person.Id))
                .Select(other => $"{other.Title} · {other.Time:HH:mm}–{other.EndTime:HH:mm}");
            return string.Join(" · ", conflicts.Prepend(person.DisplayName));
        }));
}
