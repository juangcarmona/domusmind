namespace DomusMind.Modules.Operation.Contracts;

/// <summary>Scheduled maintenance recipes stop with all the agents (BR-STOPPING-AGENTS). Only the operator starts them again.</summary>
public interface IScheduledMaintenance
{
    /// <summary>Stops the recipes that an operator of this household approved. A run that has not started does not start.</summary>
    Task StopAsync(Guid familyId, CancellationToken cancellationToken);
}
