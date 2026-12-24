using DomusMind.Modules.Platform.Persistence;

namespace DomusMind.Modules.Platform.Queue;

/// <summary>Red skeleton: the queue operations are not written yet.</summary>
internal sealed class WorkQueue(PlatformDbContext db, TimeProvider clock, Microsoft.Extensions.Options.IOptions<WorkQueueOptions> options)
{
    public Task<WorkItemId> EnqueueAsync(EnqueueRequest request, CancellationToken ct) => throw new NotImplementedException();
    public Task<WorkLease?> ClaimAsync(string claimedBy, CancellationToken ct) => throw new NotImplementedException();
    public Task<LeaseResult> HeartbeatAsync(WorkItemId id, int generation, CancellationToken ct) => throw new NotImplementedException();
    public Task<LeaseResult> CompleteAsync(WorkItemId id, int generation, string outcomeJson, CancellationToken ct) => throw new NotImplementedException();
    public Task<LeaseResult> FailAsync(WorkItemId id, int generation, string code, bool retryable, string? outcomeJson, CancellationToken ct) => throw new NotImplementedException();
    public Task<ReapResult> ReapAsync(CancellationToken ct) => throw new NotImplementedException();
    public Task<WorkItem?> GetAsync(WorkItemId id, CancellationToken ct) => throw new NotImplementedException();
}
