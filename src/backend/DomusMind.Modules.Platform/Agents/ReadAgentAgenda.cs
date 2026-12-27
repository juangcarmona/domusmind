using System.Globalization;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Reads scheduled shared household Plans for one civil day on behalf of Elephant's live requester.</summary>
internal static class ReadAgentAgenda
{
    internal sealed record Query(AgentPrincipal Agent, string Day) : IQuery<AgendaReadToolResponse?>;

    internal const int Limit = 30;

    internal sealed class Handler(IUserFamilyAccessReader households, IHouseholdReader members,
        ICalendarPlanReader plans, TimeProvider clock) : IQueryHandler<Query, AgendaReadToolResponse?>
    {
        public async Task<AgendaReadToolResponse?> Handle(Query query, CancellationToken ct)
        {
            var member = query.Agent.MemberId;
            if (await households.GetFamilyIdForUserAsync(member, ct) is not { } family
                || await members.FindMemberByAccountAsync(family, member, ct) is not { Role: "Adult" })
                return null;

            var day = await ResolveDayAsync(query.Day, family, ct);
            if (day is not { } date)
                return new(null, [], false);

            var rows = await plans.GetScheduledAsync(family, null, date, date, Limit + 1, ct);
            if (await households.GetFamilyIdForUserAsync(member, ct) != family
                || await members.FindMemberByAccountAsync(family, member, ct) is not { Role: "Adult" })
                return null;

            return new(date, rows.Take(Limit).Select(plan => new AgendaPlanToolItem(
                plan.Id, plan.Title, plan.Date, plan.Time, plan.EndDate, plan.EndTime)).ToArray(), rows.Count > Limit);
        }

        private async Task<DateOnly?> ResolveDayAsync(string value, Guid family, CancellationToken ct)
        {
            if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return date;
            if (value is not ("today" or "tomorrow"))
                return null;

            var zoneId = (await members.GetSettingsAsync(family, ct))?.TimeZoneId;
            if (string.IsNullOrEmpty(zoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone))
                return null;

            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
            return value == "today" ? today : today.AddDays(1);
        }
    }
}
