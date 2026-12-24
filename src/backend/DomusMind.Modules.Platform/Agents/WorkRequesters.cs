using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Answers which member a live claim works for. A stale claim or a work item of another kind has no requester.</summary>
internal sealed class WorkRequesters(WorkQueue queue) : IWorkRequesters
{
    public async Task<Guid?> RequesterOfAsync(Guid itemId, int generation, CancellationToken cancellationToken)
    {
        var item = await queue.GetAsync(new WorkItemId(itemId), cancellationToken);
        return item is { Status: WorkStatus.Claimed } && item.LeaseGeneration == generation && item.Kind == AgentRequestPayload.Kind
            ? AgentRequestPayload.RequestedBy(item.Payload)
            : null;
    }
}
