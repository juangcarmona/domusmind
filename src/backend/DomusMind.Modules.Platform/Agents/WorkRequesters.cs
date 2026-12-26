using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Answers which member a live claim works for. A stale claim or a work item of another kind has no requester.</summary>
internal sealed class WorkRequesters(WorkQueue queue, TimeProvider clock) : IWorkRequesters
{
    public async Task<Guid?> RequesterOfAsync(Guid itemId, int generation, CancellationToken cancellationToken)
    {
        var check = await WorkCall.CheckAsync(queue, clock, itemId, generation, cancellationToken);
        return check is { Refusal: null, Item: { Status: WorkStatus.Claimed, Kind: AgentRequestPayload.Kind } item }
            ? AgentRequestPayload.RequestedBy(item.Payload)
            : null;
    }
}
