using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Skills;

namespace DomusMind.Agents.Host.Core;

/// <summary>Writes operator notices through the core's agent API under the work token of the skill work being done.</summary>
internal sealed class CoreSkillNotices(CoreClient core) : ISkillNotices
{
    public async Task WriteAsync(string workToken, Guid itemId, OperatorNoticeRequest notice, CancellationToken cancellationToken)
    {
        if (await core.WriteOperatorNoticeAsync(workToken, itemId, notice, cancellationToken) == LeaseCall.Lost)
            throw new InvalidOperationException("The core refused the claim while the notice was written.");
    }
}
