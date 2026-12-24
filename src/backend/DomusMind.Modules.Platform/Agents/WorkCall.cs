using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// The check every call about an item makes before it acts (ADR-0022 decision 3): the work token must name this item,
/// the item must exist, and its stored lease generation must be the one the token carries. The token alone grants nothing.
/// </summary>
internal static class WorkCall
{
    internal readonly record struct Check(CallStatus? Refusal, int Generation);

    public static async Task<Check> CheckAsync(WorkQueue queue, AgentCaller caller, Guid itemId, CancellationToken cancellationToken)
    {
        if (caller.ItemId != itemId || caller.Generation is not { } generation)
            return new Check(CallStatus.Forbidden, 0);

        var item = await queue.GetAsync(new WorkItemId(itemId), cancellationToken);
        if (item is null) return new Check(CallStatus.NotFound, generation);
        if (item.LeaseGeneration != generation) return new Check(CallStatus.Conflict, generation);
        return new Check(null, generation);
    }
}
