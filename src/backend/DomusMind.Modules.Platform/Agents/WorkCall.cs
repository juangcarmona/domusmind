using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// The check every call about an item makes before it acts (ADR-0022 decision 3): the item must exist, its stored lease
/// generation must be the one the token carries, and a claim must not have outlived its lease. The token alone grants nothing.
/// </summary>
internal static class WorkCall
{
    internal readonly record struct Check(AgentRefusal? Refusal, WorkItem? Item);

    public static async Task<Check> CheckAsync(WorkQueue queue, TimeProvider clock, Guid itemId, int generation, CancellationToken cancellationToken)
    {
        var item = await queue.GetAsync(new WorkItemId(itemId), cancellationToken);
        if (item is null) return new Check(AgentRefusal.NotFound, null);
        if (item.LeaseGeneration != generation) return new Check(AgentRefusal.Conflict, item);

        // A root that stops cannot authorize more work by its parts, even if a part predates queue cleanup.
        // Queued roots still authorize their parts during a retry (ADR-0022 decision 5).
        if (item.CancelledAt is not null) return new Check(AgentRefusal.Conflict, item);
        var now = clock.GetUtcNow();
        if (item.ParentId is { } parent &&
            ((await queue.GetAsync(new WorkItemId(parent), cancellationToken)) is not
                { CancelledAt: null, Status: WorkStatus.Queued or WorkStatus.Claimed } root || root.DeadlineAt <= now))
            return new Check(AgentRefusal.Conflict, item);

        // A claim whose lease ran out is no longer the claim, even before the reaper has requeued it. A completed or failed
        // item has no lease, and a repeated complete for the same generation stays idempotent.
        if (item.Status == WorkStatus.Claimed && item.LeaseExpiresAt is { } until && until <= now)
            return new Check(AgentRefusal.Conflict, item);

        // The reaper returns a lapsed claim to the queue (or fails it) with outcome lease_lost and the same generation. That
        // claim is gone too; only the next claim, with a higher generation, speaks for the item.
        if (item.Status != WorkStatus.Claimed && item.OutcomeCode == AgentOutcomeCodes.LeaseLost)
            return new Check(AgentRefusal.Conflict, item);
        return new Check(null, item);
    }
}
