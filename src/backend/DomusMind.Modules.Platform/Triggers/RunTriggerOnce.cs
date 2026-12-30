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
/// Runs the job once now, as a manual occurrence of its own. It uses no scheduled slot and does not change the trigger's state.
/// It is allowed in any state except removed, but every grant is checked as for a scheduled run, and never while another
/// occurrence of the trigger runs (two never run together).
/// </summary>
internal static class RunTriggerOnce
{
    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapPost("/{id:guid}/runs", async (Guid id, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(id), cancellationToken)).ToHttp(started => Results.Accepted($"/api/platform/triggers/{id}/occurrences", started)))
            .Produces<StartedOccurrence>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(Guid Id) : ICommand<CallResult<StartedOccurrence>>;

    internal sealed class Handler(
        ITriggerCallers callers, PlatformDbContext db, OccurrenceRunner runner, TimeProvider clock, ILogger<Handler> logger)
        : ICommandHandler<Command, CallResult<StartedOccurrence>>
    {
        public async Task<CallResult<StartedOccurrence>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (await callers.ResolveAsync(cancellationToken) is not { } caller) return CallResult<StartedOccurrence>.Failed(CallStatus.Forbidden);

            OccurrenceId id;
            await using (var transaction = await db.Database.BeginTransactionAsync(cancellationToken))
            {
                var trigger = await TriggerStore.LockTriggerAsync(db, new TriggerId(command.Id), cancellationToken);
                if (trigger is null || trigger.Job == TriggerJobs.RecurringAgenda || trigger.HouseholdId != caller.HouseholdId || trigger.IsRemoved) return CallResult<StartedOccurrence>.Failed(CallStatus.NotFound);
                if (await TriggerStore.HasActiveAsync(db, trigger.Id, cancellationToken)) return CallResult<StartedOccurrence>.Failed(CallStatus.Conflict);

                var now = clock.GetUtcNow();
                var occurrence = TriggerStore.NewOccurrence(trigger, OccurrenceOrigins.Manual, $"m:{Guid.NewGuid():N}", null, now, now, caller.UserId);
                db.TriggerOccurrences.Add(occurrence);
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                id = occurrence.Id;
            }

            try
            {
                await runner.RunAsync(id, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The occurrence is durable and pending; the scheduler runs it on its next pass.
                logger.LogWarning(exception, "A manual trigger run could not start at once; the scheduler will pick it up.");
            }

            return CallResult<StartedOccurrence>.Ok(new StartedOccurrence(id.Value));
        }
    }
}

internal sealed record StartedOccurrence(Guid OccurrenceId);
