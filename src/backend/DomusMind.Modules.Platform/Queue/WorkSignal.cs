namespace DomusMind.Modules.Platform.Queue;

/// <summary>Red skeleton.</summary>
internal sealed class WorkSignal
{
    public long Version => throw new NotImplementedException();
    public void Pulse() => throw new NotImplementedException();
    public Task WaitAsync(long seenVersion, TimeSpan timeout, CancellationToken ct) => throw new NotImplementedException();
}
