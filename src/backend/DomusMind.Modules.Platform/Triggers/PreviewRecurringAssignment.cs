using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Triggers;

internal static class PreviewRecurringAssignment
{
    private const string TelegramGroup = "telegram-family-group";
    private const string Agenda = "agenda";
    private const int PromptLimit = 4000;

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/agents/assignments/preview", async (RecurringAssignmentPreviewRequest input,
                IQueryDispatcher queries, CancellationToken ct) =>
                (await queries.Dispatch(new Query(input), ct)).ToHttp(Results.Ok))
            .RequireAuthorization()
            .WithTags("Recurring agent assignments")
            .Produces<RecurringAssignmentPreview>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Query(RecurringAssignmentPreviewRequest Input) : IQuery<CallResult<RecurringAssignmentPreview>>;

    internal sealed class Handler(ICurrentUser current, IUserFamilyAccessReader access, IHouseholdReader members,
        WorkQueue queue, IFamilyAgentNames names, TimeProvider clock, IRecurringAgendaAudience? audience = null)
        : IQueryHandler<Query, CallResult<RecurringAssignmentPreview>>
    {
        public async Task<CallResult<RecurringAssignmentPreview>> Handle(Query query, CancellationToken ct)
        {
            if (current.UserId is not { } requester
                || await access.GetFamilyIdForUserAsync(requester, ct) is not { } household
                || await members.FindMemberByAccountAsync(household, requester, ct) is not { Role: "Adult", IsManager: true })
                return CallResult<RecurringAssignmentPreview>.Failed(CallStatus.Forbidden);

            var input = query.Input;
            if (input.Destination != TelegramGroup || input.Sources is not [Agenda]
                || input.Prompt is not { Length: > 0 and <= PromptLimit } || string.IsNullOrWhiteSpace(input.Prompt)
                || !TriggerTiming.TryZone(input.TimeZoneId, out var zone)
                || Times(input.Schedule) is not { } week)
                return CallResult<RecurringAssignmentPreview>.Failed(CallStatus.Invalid);

            if (string.IsNullOrWhiteSpace(input.Agent) || AgentCatalogue.Find(input.Agent) is not { } agent
                || !agent.Tools.Contains(ToolNames.ReadAgenda)
                || !await queue.IsFamilyAgentAdmittedAsync(household, input.Agent, ct))
                return CallResult<RecurringAssignmentPreview>.Failed(CallStatus.NotFound);

            if (audience is null || await audience.ReviewAsync(household, requester, ct) is not { } group)
                return CallResult<RecurringAssignmentPreview>.Failed(CallStatus.Conflict);

            var name = await names.FindAsync(household, input.Agent, ct)
                ?? char.ToUpperInvariant(agent.Name[0]) + agent.Name[1..];
            var slots = TriggerTiming.Next(default, zone, clock.GetUtcNow(), 7, week)
                .Select(slot => new RecurringAssignmentSlot(slot.LocalDate, slot.Skipped is null ? slot.DueAt : null, slot.Skipped))
                .ToArray();
            return CallResult<RecurringAssignmentPreview>.Ok(new(input.Agent, name, input.Prompt, zone.Id,
                input.Schedule, input.Sources, TelegramGroup, group.Conversation, group.Recipients, slots));
        }

        private static TimeOnly?[]? Times(IReadOnlyList<RecurringScheduleRule>? rules)
        {
            if (rules is not { Count: > 0 and <= 7 }) return null;
            var week = new TimeOnly?[7];
            foreach (var rule in rules)
            {
                if (rule?.Days is not { Count: > 0 and <= 7 } || !TriggerTiming.TryParseAt(rule.AtLocal, out var when))
                    return null;
                foreach (var day in rule.Days)
                {
                    if (!Enum.IsDefined(day) || week[(int)day] is not null) return null;
                    week[(int)day] = when;
                }
            }

            return week;
        }
    }
}
