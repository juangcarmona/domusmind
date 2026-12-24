namespace DomusMind.Modules.Platform.Queue;

/// <summary>Red skeleton.</summary>
internal sealed class WorkLongPoll
{
    public Task<WorkLease?> ClaimAsync(string claimedBy, TimeSpan wait, CancellationToken ct) => throw new NotImplementedException();
}
