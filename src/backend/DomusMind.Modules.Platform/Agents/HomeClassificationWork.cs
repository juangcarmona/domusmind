using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;

namespace DomusMind.Modules.Platform.Agents;

internal sealed class HomeClassificationWork(WorkQueue queue, IAgentGrants grants) : IHomeClassificationWork
{
    public async Task<bool> IsReviewableAsync(Guid requestId, Guid familyId, Guid userId, CancellationToken ct)
    {
        var item = await queue.GetAsync(new WorkItemId(requestId), ct);
        return item is { Kind: AgentRequestPayload.Kind, Status: WorkStatus.Completed, CancelledAt: null, ParentId: null }
            && AgentRequestPayload.FamilyIdOf(item.Payload) == familyId
            && AgentRequestPayload.RequestedBy(item.Payload) == userId
            && await queue.IsFamilyAgentAdmittedAsync(familyId, AgentCatalogue.Gecko, ct)
            && await grants.GrantForAsync(requestId, userId, ct) is { } grant
            && grant.Tools.Contains(DomusMind.Agents.Contracts.ToolNames.ProposeHomeClassification);
    }
}
