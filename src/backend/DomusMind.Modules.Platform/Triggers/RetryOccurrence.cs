using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// Retries an occurrence that did not run. The retry is an occurrence of its own with one durable key per retried occurrence, so
/// pressing it twice runs it once. It runs through the same checks as any run, so a grant revoked since is honoured, and it uses no scheduled slot.
/// </summary>
internal static class RetryOccurrence
{
    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapPost("/occurrences/{id:guid}/retry", async (Guid id, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(id), cancellationToken)).ToHttp(started => Results.Accepted(value: started)))
            .Produces<StartedOccurrence>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(Guid Id) : ICommand<CallResult<StartedOccurrence>>;

    internal sealed class Handler(ITriggerCallers callers, PlatformDbContext db, OccurrenceRunner runner, TimeProvider clock, ILogger<Handler> logger)
        : ICommandHandler<Command, CallResult<StartedOccurrence>>
    {
        public async Task<CallResult<StartedOccurrence>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (await callers.ResolveAsync(cancellationToken) is not { } caller) return CallResult<StartedOccurrence>.Failed(CallStatus.Forbidden);
            var original = await db.TriggerOccurrences.AsNoTracking()
                .SingleOrDefaultAsync(o => o.Id == new OccurrenceId(command.Id) && o.HouseholdId == caller.HouseholdId, cancellationToken);
            if (original is null || original.Cause == OccurrenceCauses.StartWindowPassed && original.OwnerId != caller.UserId)
                return CallResult<StartedOccurrence>.Failed(CallStatus.NotFound);

            var key = $"r:{original.Id.Value:N}";
            OccurrenceId retry;
            await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
            {
                var trigger = await TriggerStore.LockTriggerAsync(db, original.TriggerId, cancellationToken);
                if (trigger is null || trigger.Job == TriggerJobs.RecurringAgenda || trigger.IsRemoved) return CallResult<StartedOccurrence>.Failed(CallStatus.NotFound);
                if (await db.TriggerOccurrences.AsNoTracking().SingleOrDefaultAsync(o => o.TriggerId == trigger.Id && o.Key == key, cancellationToken) is { } existing)
                    return CallResult<StartedOccurrence>.Ok(new StartedOccurrence(existing.Id.Value));
                var current = await db.TriggerOccurrences.AsNoTracking().SingleAsync(o => o.Id == original.Id, cancellationToken);
                if (current.Status != OccurrenceStatuses.DidNotRun || await TriggerStore.HasActiveAsync(db, trigger.Id, cancellationToken))
                    return CallResult<StartedOccurrence>.Failed(CallStatus.Conflict);

                var now = clock.GetUtcNow();
                var occurrence = TriggerStore.NewOccurrence(trigger, OccurrenceOrigins.Retry, key, null, now, now, caller.UserId, original.Id.Value);
                db.TriggerOccurrences.Add(occurrence);
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                retry = occurrence.Id;
            }

            await RunSafelyAsync(retry, cancellationToken);
            return CallResult<StartedOccurrence>.Ok(new StartedOccurrence(retry.Value));
        }

        private async Task RunSafelyAsync(OccurrenceId id, CancellationToken cancellationToken)
        {
            try
            {
                await runner.RunAsync(id, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "A trigger retry could not start at once; the scheduler will pick it up.");
            }
        }
    }
}
