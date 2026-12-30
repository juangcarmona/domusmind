using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;

namespace DomusMind.Modules.Platform.Queue;

internal sealed class KnowledgeIndexWork(WorkQueue queue, TimeProvider time) : IKnowledgeIndexWork
{
    internal const string Kind = "knowledge-index";

    public async Task<IReadOnlyDictionary<KnowledgeIndexTarget, KnowledgeIndexProgress>> ReadProgressAsync(
        IReadOnlyCollection<KnowledgeIndexTarget> targets, CancellationToken cancellationToken)
    {
        if (targets.Count == 0) return new Dictionary<KnowledgeIndexTarget, KnowledgeIndexProgress>();
        var byKey = targets.ToDictionary(target => KeyFor(JsonSerializer.Serialize(target)));
        var progress = await queue.ReadIndexProgressAsync(byKey.Keys.ToArray(), cancellationToken);
        return progress.ToDictionary(pair => byKey[pair.Key], pair => pair.Value);
    }

    public async Task EnqueueAsync(KnowledgeIndexTarget target, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(target);
        await queue.EnqueueAsync(new EnqueueRequest(Kind, "", payload, KeyFor(payload),
            time.GetUtcNow().AddDays(1), MaxAttempts: 3), cancellationToken);
    }

    private static string KeyFor(string payload) =>
        Kind + ":" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));

    public async Task<KnowledgeIndexLease?> ClaimAsync(TimeSpan leaseDuration, CancellationToken cancellationToken)
    {
        var claim = await queue.ClaimAsync(Kind, cancellationToken, Kind, leaseDuration);
        if (claim is null) return null;
        var target = JsonSerializer.Deserialize<KnowledgeIndexTarget>(claim.PayloadJson)
            ?? throw new InvalidOperationException("The index work target is missing.");
        return new KnowledgeIndexLease(claim.Id.Value, claim.Generation, target, claim.Attempt);
    }

    public Task CompleteAsync(KnowledgeIndexLease lease, CancellationToken cancellationToken) =>
        queue.CompleteAsync(new WorkItemId(lease.Id), lease.Generation, "{}", cancellationToken);

    public Task FailAsync(KnowledgeIndexLease lease, string code, bool retryable, CancellationToken cancellationToken) =>
        queue.FailAsync(new WorkItemId(lease.Id), lease.Generation, code, retryable, null, cancellationToken);
}
