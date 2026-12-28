using System.Data.Common;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>BR-STOPPING-AGENTS: stopping Owl closes household proposal admission.</summary>
internal sealed class HouseholdProposalAdmission(WorkQueue queue) : IHouseholdProposalAdmission
{
    public Task<bool> IsOpenAsync(Guid householdId, CancellationToken cancellationToken) =>
        queue.IsFamilyAgentAdmittedAsync(householdId, AgentRequestPayload.DefaultAgent, cancellationToken);

    public Task<bool> LockDecisionAsync(Guid householdId, DbTransaction transaction, CancellationToken cancellationToken) =>
        WorkQueue.LockHouseholdProposalDecisionAsync(householdId, transaction, cancellationToken);
}
