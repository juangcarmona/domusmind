using DomusMind.Modules.Platform.Contracts;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Knowledge.Extraction;

internal sealed class PlatformIndexJobQueue(IKnowledgeIndexWork work, IOptions<KnowledgeOptions> options) : IIndexJobQueue
{
    private KnowledgeIndexLease? activeLease;

    public async Task<IndexJob?> ClaimAsync(CancellationToken cancellationToken)
    {
        activeLease = await work.ClaimAsync(options.Value.ExtractionTimeLimit + TimeSpan.FromMinutes(1), cancellationToken);
        return activeLease is { } lease
            ? new IndexJob(lease.Id, lease.Target.OwningModule, lease.Target.SourceId, lease.Target.Version, lease.Attempt)
            : null;
    }

    public Task CompleteAsync(IndexJob job, CancellationToken cancellationToken) =>
        work.CompleteAsync(LeaseFor(job), cancellationToken);

    public Task FailAsync(IndexJob job, string code, bool retryable, CancellationToken cancellationToken) =>
        work.FailAsync(LeaseFor(job), code, retryable, cancellationToken);

    private KnowledgeIndexLease LeaseFor(IndexJob job) =>
        activeLease is { } lease && lease.Id == job.Id
            ? lease : throw new InvalidOperationException("The index job does not belong to this claim.");
}
