using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

internal sealed partial class OperatorNodeAdmission
{
    private async Task<AgentDerivation> AuthorizeApplicationAsync(WorkItem item, int generation, CancellationToken ct)
    {
        if (applicationProfile is null || applicationAuthority is null || item.Agent != OperatorNodeWork.Agent
            || item.Id.Value != item.RootId || item.Depth != 0 || item.Routing != WorkRouting.LocalOnly || item.CancelledAt is not null
            || item.LeaseGeneration != generation || item.Status is not (WorkStatus.Claimed or WorkStatus.Completed)
            || item.Status == WorkStatus.Claimed && (item.DeadlineAt <= clock.GetUtcNow()
                || item.LeaseExpiresAt is not { } lease || lease <= clock.GetUtcNow())) return AgentDerivation.Refused(AgentRefusal.Forbidden);
        EnqueueRepositoryApplication.Payload? payload;
        try { payload = JsonSerializer.Deserialize<EnqueueRepositoryApplication.Payload>(item.Payload); }
        catch (JsonException) { return AgentDerivation.Refused(AgentRefusal.Forbidden); }
        if (payload is null || payload.ApplicationId == Guid.Empty || item.Requester != payload.Owner
            || applicationProfile.Current(payload.Owner) is not { } current || current.NodeId != payload.Node || current.Revision != payload.Revision)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);
        var confirmed = await applicationAuthority.CurrentAsync(payload.ApplicationId, item.RootId, payload.Owner,
            payload.Node, payload.Revision, payload.SpecificationDigest, ct);
        if (confirmed is null || confirmed.WorkNotAfter != item.DeadlineAt) return AgentDerivation.Refused(AgentRefusal.Forbidden);
        IReadOnlySet<string> tools = new HashSet<string>([RepositoryApplicationWork.Tool], StringComparer.Ordinal);
        return AgentDerivation.Allowed(new(item.Id.Value, generation, item.RootId, item.Agent, payload.Owner,
            new(item.RootId, payload.Owner, tools), tools, item.Kind, payload.Node, item.DeadlineAt,
            RepositoryApplicationId: payload.ApplicationId));
    }
}
