using DomusMind.Modules.Operation.Domain;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Decides how a node is shown (FR-NODE-OBSERVATIONS). Observed: a verified reading inside the window. LastSeen: the node
/// called the core inside the window but has no fresh reading. Unknown: it was seen or observed before but not within the
/// window. Configured: it was never seen and never observed, so it is not shown as running.
/// </summary>
internal static class Freshness
{
    public static FreshnessLabel Of(DateTimeOffset? lastSeenAt, DateTimeOffset? lastObservedAt, DateTimeOffset now, TimeSpan window)
    {
        if (lastObservedAt is { } observed && now - observed <= window)
        {
            return FreshnessLabel.Observed;
        }

        if (lastSeenAt is { } seen)
        {
            return now - seen <= window ? FreshnessLabel.LastSeen : FreshnessLabel.Unknown;
        }

        return lastObservedAt is null ? FreshnessLabel.Configured : FreshnessLabel.Unknown;
    }
}
