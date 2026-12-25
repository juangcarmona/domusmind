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
            var occurrences = db.TriggerOccurrences.AsNoTracking().Where(o => o.HouseholdId == caller.HouseholdId);

            if (query.TriggerId is { } trigger)
            {
                if (!await db.WorkTriggers.AnyAsync(t => t.Id == new TriggerId(trigger) && t.HouseholdId == caller.HouseholdId, cancellationToken))
                    return CallResult<IReadOnlyList<OccurrenceView>>.Failed(CallStatus.NotFound);
                occurrences = occurrences.Where(o => o.TriggerId == new TriggerId(trigger));
            }

            var rows = await occurrences.OrderBy(o => o.DueAt).ThenBy(o => o.CreatedAt).ToListAsync(cancellationToken);
            if (query.NeedsAttention)
            {
                var retried = await db.TriggerOccurrences.AsNoTracking().Where(o => o.RetryOf != null).Select(o => o.RetryOf!.Value).ToListAsync(cancellationToken);
                rows = [.. rows.Where(o => o.OwnerId == caller.UserId && NeedsAttention(o, retried))];
            }

            return CallResult<IReadOnlyList<OccurrenceView>>.Ok([.. rows.Select(OccurrenceView.From)]);
        }

        private static bool NeedsAttention(TriggerOccurrence o, List<Guid> retried) =>
            (o.Status == OccurrenceStatuses.DidNotRun && !retried.Contains(o.Id.Value)) || o.Delivery == OccurrenceDeliveries.Uncertain;
    }
}

/// <summary>What the operator sees of one occurrence: result and delivery apart, the owner it ran under and the grants in force. <c>CauseKnown</c> is false when the product can only say that it did not start in time.</summary>
internal sealed record OccurrenceView(
    Guid Id, Guid TriggerId, string Origin, string? LocalDate, DateTimeOffset DueAt, string Status, string? Result, string? Cause,
    Guid Owner, TriggerGrantsView Grants, string Delivery, string? DeliveryCause, string? Draft, Guid? RetryOf, DateTimeOffset? CompletedAt, bool CauseKnown)
{
    public static OccurrenceView From(TriggerOccurrence o) => new(
        o.Id.Value, o.TriggerId.Value, o.Origin, o.LocalDate?.ToString("yyyy-MM-dd"), o.DueAt, o.Status, o.Result, o.Cause, o.OwnerId,
        new TriggerGrantsView(o.SourceGranted, o.ExecutionGranted, o.PublicationGranted), o.Delivery, o.DeliveryCause, o.Draft, o.RetryOf, o.CompletedAt,
        o.Cause is not null && o.Cause != OccurrenceCauses.StartWindowPassed);
}
