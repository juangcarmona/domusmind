namespace DomusMind.Modules.Chats.Contracts;

/// <summary>Answers whether a plan (calendar event) can still receive an assistant proposal; implemented by the host.</summary>
public interface IChatPlanTargets
{
    /// <summary>True when the plan exists in the household and is not cancelled.</summary>
    Task<bool> IsActivePlanAsync(Guid familyId, Guid planId, CancellationToken cancellationToken);
}
