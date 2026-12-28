using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Ends expired leases. A reading returns to the queue. An action is never run again (BR-MACHINE-CHANGES): its outcome
/// becomes Unknown, because the node may have run it before it went silent.
/// </summary>
internal static class LeaseExpiry
{
    public static async Task SweepAsync(OperationDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var expired = await db.Requests
            .Where(r => r.State == RequestState.Claimed && r.LeaseUntil <= now)
            .ToListAsync(cancellationToken);
        if (expired.Count == 0)
        {
            return;
        }

        foreach (var request in expired)
        {
            request.LeaseUntil = null;
            if (NodeCatalogue.IsAction(request.CapabilityId))
            {
                request.State = RequestState.Expired;
                request.Outcome = "Unknown";
                request.CompletedAt = now;
            }
            else
            {
                request.State = RequestState.Queued;
                request.ClaimedAt = null;
            }
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A claim or a result changed the same request first; the sweep is best effort and the next call repeats it.
            foreach (var request in expired)
            {
                db.Entry(request).State = EntityState.Detached;
            }
        }
    }
}
