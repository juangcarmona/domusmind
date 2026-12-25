using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Modules.Operation;

/// <summary>
/// A deterministic Home Assistant for development and tests: states are set by hand, reads and sends are counted and faults
/// can be switched on. It is the only adapter in this change; no live installation, address or credential is used.
/// </summary>
internal sealed class SimulatedHomeAssistant(TimeProvider time) : IHomeReadingAdapter, IHomeActionAdapter
{
    private readonly object gate = new();
    private readonly Dictionary<string, HomeObservation> states = new(StringComparer.Ordinal);
    private readonly List<(string Entity, HomeActionVerb Verb)> sent = [];
    private int reads;

    public int Reads => Volatile.Read(ref reads);
    public IReadOnlyList<(string Entity, HomeActionVerb Verb)> Sent { get { lock (gate) return [.. sent]; } }
    public bool Unreachable { get; set; }

    /// <summary>The device does not apply the command or does not report that it did.</summary>
    public bool ReportsChange { get; set; } = true;

    /// <summary>The home answers that it refuses the action.</summary>
    public bool Rejects { get; set; }

    /// <summary>The action is applied but the reply never arrives (a timeout after the command was sent).</summary>
    public bool LosesReply { get; set; }
    public Action? DuringRead { get; set; }
    public Action? BeforeSend { get; set; }

    public void Set(string entityId, string value, string? unit, DateTimeOffset observedAt)
    {
        lock (gate) states[entityId] = new HomeObservation(value, unit, entityId, observedAt);
    }

    public Task<HomeObservation?> ReadAsync(Guid connectionId, string entityId, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref reads);
        if (Unreachable) throw new HttpRequestException("The simulated home is unreachable.");
        DuringRead?.Invoke();
        lock (gate) return Task.FromResult(states.TryGetValue(entityId, out var observation) ? observation : null);
    }

    public Task<HomeSendResult> SendAsync(Guid connectionId, string entityId, HomeActionVerb verb, CancellationToken cancellationToken)
    {
        BeforeSend?.Invoke();
        if (Unreachable) throw new HttpRequestException("The simulated home is unreachable.");
        if (Rejects) return Task.FromResult(HomeSendResult.Rejected);
        lock (gate)
        {
            sent.Add((entityId, verb));
            if (ReportsChange) states[entityId] = new HomeObservation(HomeActions.ExpectedState(verb), null, entityId, time.GetUtcNow());
        }

        if (LosesReply) throw new TimeoutException("The simulated reply was lost.");
        return Task.FromResult(HomeSendResult.Accepted);
    }
}
