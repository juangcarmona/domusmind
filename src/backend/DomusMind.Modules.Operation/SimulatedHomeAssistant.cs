namespace DomusMind.Modules.Operation;

/// <summary>
/// A deterministic Home Assistant for development and tests: states are set by hand, reads are counted and a fault can be
/// switched on. It is the only adapter in this change; no live installation, address or credential is used.
/// </summary>
internal sealed class SimulatedHomeAssistant(TimeProvider time) : IHomeReadingAdapter
{
    private readonly Dictionary<string, HomeObservation> states = new(StringComparer.Ordinal);
    private int reads;

    public int Reads => Volatile.Read(ref reads);
    public bool Unreachable { get; set; }
    public Action? DuringRead { get; set; }
    public TimeProvider Time => time;

    public void Set(string entityId, string value, string? unit, DateTimeOffset observedAt) =>
        states[entityId] = new HomeObservation(value, unit, entityId, observedAt);

    public Task<HomeObservation?> ReadAsync(Guid connectionId, string entityId, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref reads);
        if (Unreachable) throw new HttpRequestException("The simulated home is unreachable.");
        DuringRead?.Invoke();
        return Task.FromResult(states.TryGetValue(entityId, out var observation) ? observation : null);
    }
}
