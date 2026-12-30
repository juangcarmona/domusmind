namespace DomusMind.Api.Tests.Operation;

/// <summary>Timing only: releases a real provider call or observes its caller cancellation. It generates no response.</summary>
internal sealed class HeldLocalModel(HttpMessageHandler inner) : DelegatingHandler(inner)
{
    internal sealed class Hold
    {
        internal TaskCompletionSource Arrived { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private Hold? _next;
    internal Hold HoldNext()
    {
        var hold = new Hold();
        if (Interlocked.CompareExchange(ref _next, hold, null) is not null) throw new InvalidOperationException("One held call at a time.");
        return hold;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (Interlocked.Exchange(ref _next, null) is { } hold)
        {
            hold.Arrived.TrySetResult();
            await hold.Release.Task.WaitAsync(ct);
        }
        return await base.SendAsync(request, ct);
    }
}
