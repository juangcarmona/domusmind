namespace DomusMind.Modules.Platform.Queue;

/// <summary>
/// In-process wake-up for long-poll waiters. <see cref="Pulse"/> runs when PostgreSQL delivers a notification (or the
/// listener reconnects). A waiter reads <see cref="Version"/> before it looks for work and waits on that version, so a
/// pulse that lands between "no work found" and "start waiting" is not lost.
/// </summary>
internal sealed class WorkSignal
{
    private readonly object gate = new();
    private long version;
    private TaskCompletionSource next = NewSource();

    public long Version
    {
        get { lock (gate) return version; }
    }

    public void Pulse()
    {
        TaskCompletionSource released;
        lock (gate)
        {
            version++;
            released = next;
            next = NewSource();
        }

        released.TrySetResult();
    }

    /// <summary>Returns when the signal moves past <paramref name="seenVersion"/>, the timeout elapses or the token is cancelled (which throws).</summary>
    public async Task WaitAsync(long seenVersion, TimeSpan timeout, CancellationToken ct)
    {
        Task pending;
        lock (gate)
        {
            if (version != seenVersion) return;
            pending = next.Task;
        }

        try
        {
            await pending.WaitAsync(timeout, ct);
        }
        catch (TimeoutException)
        {
        }
    }

    private static TaskCompletionSource NewSource() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
