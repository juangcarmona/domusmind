using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// The shared steps of every change to one trigger: the caller must be an operator of the trigger's household, a removed or
/// foreign trigger is not found, the change must be allowed from the current state, and a concurrent writer is a conflict.
/// </summary>
internal static class TriggerMutation
{
    public static async Task<CallResult<bool>> ApplyAsync(
        ITriggerCallers callers, PlatformDbContext db, Guid id, Func<WorkTrigger, bool> change, CancellationToken cancellationToken)
    {
        if (await callers.ResolveAsync(cancellationToken) is not { } caller) return CallResult<bool>.Failed(CallStatus.Forbidden);
        var trigger = await db.WorkTriggers.SingleOrDefaultAsync(t => t.Id == new TriggerId(id) && t.HouseholdId == caller.HouseholdId, cancellationToken);
        if (trigger is null || trigger.Job == TriggerJobs.RecurringAgenda || trigger.IsRemoved) return CallResult<bool>.Failed(CallStatus.NotFound);
        if (!change(trigger)) return CallResult<bool>.Failed(CallStatus.Conflict);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return CallResult<bool>.Failed(CallStatus.Conflict);
        }

        return CallResult<bool>.Ok(true);
    }
}
