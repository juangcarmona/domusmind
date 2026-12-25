using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// The grant is the requester's admitted request (BR-AGENT-WORK-IS-GRANTED): the member who made it, and the tools of the
/// family agents. Named grants, when they exist, change this one class.
/// </summary>
internal sealed class RequestGrants(WorkQueue queue) : IAgentGrants
{
    public async Task<RequestGrant?> GrantForAsync(Guid rootId, Guid member, CancellationToken cancellationToken)
    {
        var item = await queue.GetAsync(new WorkItemId(rootId), cancellationToken);
        return item is { Kind: AgentRequestPayload.Kind } && AgentRequestPayload.RequestedBy(item.Payload) == member
            ? new RequestGrant(rootId, member, AgentCatalogue.AllTools())
            : null;
    }
}
