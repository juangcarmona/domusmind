using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// A person chooses to publish the draft of one occurrence (BR-TRIGGER-IS-NOT-PUBLICATION). It needs the trigger's publication
/// grant, which is separate from reading and running. The publication is claimed with a revision check before anything is sent, so
/// one request wins; a result that is uncertain is checked first, and while the check cannot tell nothing is sent. The delivery
/// is recorded apart from the result.
/// </summary>
internal static class PublishOccurrence
{
    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapPost("/occurrences/{id:guid}/publish", async (Guid id, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(id), cancellationToken)).ToHttp(Results.Ok))
            .Produces<PublicationResult>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(Guid Id) : ICommand<CallResult<PublicationResult>>;

    internal sealed class Handler(ITriggerCallers callers, PlatformDbContext db, IPublicationSink sink, TimeProvider clock, WorkQueue queue)
        : ICommandHandler<Command, CallResult<PublicationResult>>
    {
        public async Task<CallResult<PublicationResult>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (await callers.ResolveAsync(cancellationToken) is not { } caller) return CallResult<PublicationResult>.Failed(CallStatus.Forbidden);
            var occurrence = await db.TriggerOccurrences.SingleOrDefaultAsync(
                o => o.Id == new OccurrenceId(command.Id) && o.HouseholdId == caller.HouseholdId, cancellationToken);
            if (occurrence is null || await Granted(occurrence, cancellationToken) is not { } granted) return CallResult<PublicationResult>.Failed(CallStatus.NotFound);
            if (occurrence.Status != OccurrenceStatuses.Completed || occurrence.Result != OccurrenceResults.Summarised || string.IsNullOrWhiteSpace(occurrence.Draft))
                return CallResult<PublicationResult>.Failed(CallStatus.Conflict);
            if (!granted) return CallResult<PublicationResult>.Failed(CallStatus.Forbidden);

            var key = $"trigger-occurrence:{occurrence.Id.Value:N}";
            if (await AudienceOf(occurrence, cancellationToken) is not { } audience) return CallResult<PublicationResult>.Failed(CallStatus.NotFound);
            switch (occurrence.Delivery)
            {
                case OccurrenceDeliveries.Delivered:
                    return Result(occurrence);
                case OccurrenceDeliveries.Claimed:
                    return CallResult<PublicationResult>.Failed(CallStatus.Conflict);
                case OccurrenceDeliveries.Uncertain:
                    switch (await CheckAsync(occurrence.HouseholdId, key, audience, cancellationToken))
                    {
                        case DeliveryCheck.Delivered:
                            return await SaveAsync(occurrence, OccurrenceDeliveries.Delivered, "found_by_check", cancellationToken);
                        case DeliveryCheck.Unknown:
                            return CallResult<PublicationResult>.Failed(CallStatus.Conflict);
                    }

                    break;
            }

            if (!await queue.IsFamilyAgentAdmittedAsync(occurrence.HouseholdId, TriggerRunPayload.Agent, cancellationToken))
                return CallResult<PublicationResult>.Failed(CallStatus.Forbidden);
            if (await SaveAsync(occurrence, OccurrenceDeliveries.Claimed, null, cancellationToken) is { Status: not CallStatus.Ok } lost) return lost;
            // Authority is checked again after the claim and immediately before the send.
            if (await Granted(occurrence, cancellationToken) != true
                || !await queue.IsFamilyAgentAdmittedAsync(occurrence.HouseholdId, TriggerRunPayload.Agent, cancellationToken))
            {
                await SaveAsync(occurrence, OccurrenceDeliveries.None, null, CancellationToken.None);
                return CallResult<PublicationResult>.Failed(CallStatus.Forbidden);
            }

            var report = await SendAsync(occurrence, key, audience, cancellationToken);
            return await SaveAsync(occurrence, report.Outcome switch
            {
                DeliveryOutcome.Delivered => OccurrenceDeliveries.Delivered,
                DeliveryOutcome.Failed => OccurrenceDeliveries.Failed,
                _ => OccurrenceDeliveries.Uncertain,
            }, report.Cause, CancellationToken.None);
        }

        /// <summary>Null when the trigger no longer exists or was removed; otherwise whether it holds the publication grant now.</summary>
        private async Task<bool?> Granted(TriggerOccurrence occurrence, CancellationToken cancellationToken)
        {
            var trigger = await db.WorkTriggers.AsNoTracking().Where(t => t.Id == occurrence.TriggerId && t.Job != TriggerJobs.RecurringAgenda)
                .Select(t => new { t.State, t.PublicationGranted }).SingleOrDefaultAsync(cancellationToken);
            return trigger is null || trigger.State == TriggerStates.Removed ? null : trigger.PublicationGranted;
        }

        /// <summary>
        /// An operator-only job has no family audience and no personal agent, so its result reaches only the member who created the
        /// trigger (BR-TRIGGER-IS-NOT-PUBLICATION). Neither the person who publishes nor a later owner changes that.
        /// </summary>
        private async Task<PublicationAudience?> AudienceOf(TriggerOccurrence occurrence, CancellationToken cancellationToken)
        {
            var creator = await db.WorkTriggers.AsNoTracking().Where(t => t.Id == occurrence.TriggerId && t.Job != TriggerJobs.RecurringAgenda)
                .Select(t => (Guid?)t.CreatedBy).SingleOrDefaultAsync(cancellationToken);
            return creator is { } user ? new PublicationAudience(user, TriggerRunPayload.AgentName) : null;
        }

        private async Task<DeliveryCheck> CheckAsync(Guid household, string key, PublicationAudience audience, CancellationToken cancellationToken)
        {
            try
            {
                return await sink.CheckAsync(household, key, audience, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return DeliveryCheck.Unknown;
            }
        }

        private async Task<DeliveryReport> SendAsync(TriggerOccurrence occurrence, string key, PublicationAudience audience, CancellationToken cancellationToken)
        {
            try
            {
                return await sink.SendAsync(occurrence.HouseholdId, key, occurrence.Draft!, audience, cancellationToken);
            }
            catch (Exception exception)
            {
                // The text may have left before the failure: the outcome is unknown and is checked before any new send.
                return new DeliveryReport(DeliveryOutcome.Uncertain, exception is OperationCanceledException ? "interrupted" : "sink_error");
            }
        }

        private async Task<CallResult<PublicationResult>> SaveAsync(TriggerOccurrence occurrence, string delivery, string? cause, CancellationToken cancellationToken)
        {
            occurrence.Delivery = delivery;
            occurrence.DeliveryCause = cause;
            occurrence.UpdatedAt = clock.GetUtcNow();
            occurrence.Revision++;
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return CallResult<PublicationResult>.Failed(CallStatus.Conflict);
            }

            return Result(occurrence);
        }

        private static CallResult<PublicationResult> Result(TriggerOccurrence occurrence) =>
            CallResult<PublicationResult>.Ok(new PublicationResult(occurrence.Id.Value, occurrence.Delivery, occurrence.DeliveryCause));
    }
}

/// <summary>What publishing reports: the delivery state apart from the result, and a reason code when it did not arrive or is uncertain.</summary>
internal sealed record PublicationResult(Guid OccurrenceId, string Delivery, string? Cause);
