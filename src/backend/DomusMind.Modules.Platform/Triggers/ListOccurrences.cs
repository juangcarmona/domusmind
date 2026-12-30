using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// Shows what each occurrence did, including those that did nothing (UC-MANAGE-WORK-TRIGGER postcondition). One route lists a
/// trigger's occurrences; the other lists what needs the person responsible: occurrences that did not run and have no retry yet.
/// </summary>
internal static class ListOccurrences
{
    public static void MapEndpoint(RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}/occurrences", async (Guid id, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(id, false), cancellationToken)).ToHttp(Results.Ok))
            .Produces<IReadOnlyList<OccurrenceView>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
        group.MapGet("/occurrences/needs-attention", async (IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(null, true), cancellationToken)).ToHttp(Results.Ok))
            .Produces<IReadOnlyList<OccurrenceView>>(StatusCodes.Status200OK);
    }

    internal sealed record Query(Guid? TriggerId, bool NeedsAttention) : IQuery<CallResult<IReadOnlyList<OccurrenceView>>>;

    internal sealed class Handler(ITriggerCallers callers, PlatformDbContext db) : IQueryHandler<Query, CallResult<IReadOnlyList<OccurrenceView>>>
    {
        public async Task<CallResult<IReadOnlyList<OccurrenceView>>> Handle(Query query, CancellationToken cancellationToken)
        {
            if (await callers.ResolveAsync(cancellationToken) is not { } caller) return CallResult<IReadOnlyList<OccurrenceView>>.Failed(CallStatus.Forbidden);
            var occurrences = db.TriggerOccurrences.AsNoTracking().Where(o => o.HouseholdId == caller.HouseholdId && db.WorkTriggers.Any(t => t.Id == o.TriggerId && t.Job != TriggerJobs.RecurringAgenda));

            if (query.TriggerId is { } trigger)
            {
                if (!await db.WorkTriggers.AnyAsync(t => t.Id == new TriggerId(trigger) && t.HouseholdId == caller.HouseholdId && t.Job != TriggerJobs.RecurringAgenda, cancellationToken))
                    return CallResult<IReadOnlyList<OccurrenceView>>.Failed(CallStatus.NotFound);
                occurrences = occurrences.Where(o => o.TriggerId == new TriggerId(trigger));
            }

            var rows = await occurrences.OrderBy(o => o.DueAt).ThenBy(o => o.CreatedAt).ToListAsync(cancellationToken);
            if (query.NeedsAttention)
            {
                var retried = await db.TriggerOccurrences.AsNoTracking().Where(o => o.RetryOf != null).Select(o => o.RetryOf!.Value).ToListAsync(cancellationToken);
                rows = [.. rows.Where(o => o.OwnerId == caller.UserId && NeedsAttention(o, retried))];
            }

            // The text of a draft is household content: only the owner it was made for, and the trigger's current owner, read it.
            var owners = await db.WorkTriggers.AsNoTracking().Where(t => t.HouseholdId == caller.HouseholdId).ToDictionaryAsync(t => t.Id, t => t.OwnerId, cancellationToken);
            return CallResult<IReadOnlyList<OccurrenceView>>.Ok([.. rows.Select(o =>
                OccurrenceView.From(o, o.OwnerId == caller.UserId || owners.GetValueOrDefault(o.TriggerId) == caller.UserId))]);
        }

        private static bool NeedsAttention(TriggerOccurrence o, List<Guid> retried) =>
            (o.Status == OccurrenceStatuses.DidNotRun && !retried.Contains(o.Id.Value)) || o.Delivery == OccurrenceDeliveries.Uncertain;
    }
}

/// <summary>What the operator sees of one occurrence: result and delivery apart, the owner it ran under and the grants in force. <c>CauseKnown</c> is false when the product can only say that it did not start in time. The draft text is shown only to its owners; others see <c>HasDraft</c>.</summary>
internal sealed record OccurrenceView(
    Guid Id, Guid TriggerId, string Origin, string? LocalDate, DateTimeOffset DueAt, string Status, string? Result, string? Cause,
    Guid Owner, long DefinitionRevision, TriggerGrantsView Grants, string Delivery, string? DeliveryCause, string? Draft, Guid? RetryOf, DateTimeOffset? CompletedAt, bool CauseKnown, bool HasDraft)
{
    public static OccurrenceView From(TriggerOccurrence o, bool showDraft) => new(
        o.Id.Value, o.TriggerId.Value, o.Origin, o.LocalDate?.ToString("yyyy-MM-dd"), o.DueAt, o.Status, o.Result, o.Cause, o.OwnerId, o.DefinitionRevision,
        new TriggerGrantsView(o.SourceGranted, o.ExecutionGranted, o.PublicationGranted), o.Delivery, o.DeliveryCause, showDraft ? o.Draft : null, o.RetryOf, o.CompletedAt,
        o.Cause is not null && o.Cause != OccurrenceCauses.StartWindowPassed, o.Draft is not null);
}
