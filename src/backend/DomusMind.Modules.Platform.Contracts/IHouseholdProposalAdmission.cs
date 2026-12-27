using System.Data.Common;

namespace DomusMind.Modules.Platform.Contracts;

/// <summary>Answers whether a household may offer or confirm an agent-assisted proposal at this point.</summary>
public interface IHouseholdProposalAdmission
{
    Task<bool> IsOpenAsync(Guid householdId, CancellationToken cancellationToken);

    /// <summary>Serializes a Core database decision with household stop until the caller's transaction ends.</summary>
    Task<bool> LockDecisionAsync(Guid householdId, DbTransaction transaction, CancellationToken cancellationToken);
}
