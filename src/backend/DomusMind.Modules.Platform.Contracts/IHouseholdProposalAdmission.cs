namespace DomusMind.Modules.Platform.Contracts;

/// <summary>Answers whether a household may offer or confirm an agent-assisted proposal at this point.</summary>
public interface IHouseholdProposalAdmission
{
    Task<bool> IsOpenAsync(Guid householdId, CancellationToken cancellationToken);
}
