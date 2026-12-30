using DomusMind.Modules.Platform.Persistence;

namespace DomusMind.Modules.Platform.Queue;

internal sealed record EnqueueRequest(
    string Kind,
    string Agent,
    string PayloadJson,
    string IdempotencyKey,
    DateTimeOffset DeadlineAt,
    int MaxAttempts,
    Guid? Requester = null,
    string Routing = Contracts.WorkRoutings.LocalOnly,
    Guid? WorkId = null);

/// <summary>A claimed item. <see cref="Generation"/> must accompany every later call about this claim.</summary>
internal sealed record WorkLease(
    WorkItemId Id,
    string Kind,
    string Agent,
    string PayloadJson,
    int Generation,
    int Attempt,
    int MaxAttempts,
    DateTimeOffset DeadlineAt,
    DateTimeOffset LeaseExpiresAt,
    Guid RootId);

internal enum LeaseResult
{
    /// <summary>The change was made now.</summary>
    Applied,

    /// <summary>The same change was already made for this generation; nothing changed (idempotent repeat).</summary>
    AlreadyApplied,

    /// <summary>The generation is not the current claim or the item is no longer claimed (maps to 409).</summary>
    Stale,
}

internal sealed record ReapResult(int Expired, int Requeued, int LeaseLost);
