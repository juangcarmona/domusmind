using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>Lists the triggers of the operator's household with their state, owner, grants and next occurrence. Removed triggers are not listed.</summary>
internal static class ListTriggers
{
    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapGet("/", async (IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(), cancellationToken)).ToHttp(Results.Ok))
            .Produces<IReadOnlyList<TriggerView>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query : IQuery<CallResult<IReadOnlyList<TriggerView>>>;

    internal sealed class Handler(ITriggerCallers callers, PlatformDbContext db, TimeProvider clock) : IQueryHandler<Query, CallResult<IReadOnlyList<TriggerView>>>
    {
        public async Task<CallResult<IReadOnlyList<TriggerView>>> Handle(Query query, CancellationToken cancellationToken)
        {
            if (await callers.ResolveAsync(cancellationToken) is not { } caller) return CallResult<IReadOnlyList<TriggerView>>.Failed(CallStatus.Forbidden);
            var triggers = await db.WorkTriggers.AsNoTracking()
                .Where(t => t.HouseholdId == caller.HouseholdId && t.State != TriggerStates.Removed && t.Job != TriggerJobs.RecurringAgenda)
                .OrderBy(t => t.CreatedAt).ToListAsync(cancellationToken);
            var now = clock.GetUtcNow();
            return CallResult<IReadOnlyList<TriggerView>>.Ok([.. triggers.Select(t => TriggerView.From(t, now))]);
        }
    }
}
