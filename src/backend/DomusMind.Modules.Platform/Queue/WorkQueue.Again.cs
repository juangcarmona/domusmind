using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Queue;

internal sealed partial class WorkQueue
{
    /// <summary>
    /// Queues work that a person may ask for again after it ended without effect. Work that waits, runs or was completed keeps its one
    /// effect: asking again returns it. Two people or clicks that ask again at once get the same new attempt.
    /// </summary>
    internal async Task<(WorkItemId Id, string Status)> EnqueueOrRepeatAsync(EnqueueRequest request, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            var key = attempt == 1 ? request.IdempotencyKey : $"{request.IdempotencyKey}:{attempt}";
            var earlier = await db.WorkItems.AsNoTracking().FirstOrDefaultAsync(item => item.IdempotencyKey == key, ct);
            if (earlier is null) return (await EnqueueAsync(request with { IdempotencyKey = key }, ct), WorkStatus.Queued);
            if (!EndedWithoutEffect(earlier)) return (earlier.Id, earlier.Status);
        }
    }

    // The reaper marks an item that is past its deadline a little later.
    private bool EndedWithoutEffect(WorkItem item) => item.CancelledAt is not null
        || item.Status is WorkStatus.Failed or WorkStatus.Expired or WorkStatus.Cancelled
        || item.Status is WorkStatus.Queued && item.DeadlineAt <= clock.GetUtcNow();
}
