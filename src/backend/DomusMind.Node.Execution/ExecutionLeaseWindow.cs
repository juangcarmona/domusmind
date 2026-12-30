namespace DomusMind.Node.Execution;

/// <summary>Monotonic local lifetime. A late renewal cannot revive an expired execution.</summary>
public sealed class ExecutionLeaseWindow
{
    private readonly TimeProvider _clock;
    private readonly TimeSpan _lifetime;
    private readonly TimeSpan _maximumLease;
    private readonly long _started;
    private readonly object _gate = new();
    private long _renewed;
    private TimeSpan _lease;
    private bool _hasLease;
    private bool _expired;

    public ExecutionLeaseWindow(TimeProvider clock, TimeSpan lifetime, TimeSpan maximumLease)
    {
        if (lifetime <= TimeSpan.Zero || maximumLease <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(lifetime));
        _clock = clock;
        _lifetime = lifetime;
        _maximumLease = maximumLease;
        _started = clock.GetTimestamp();
    }

    public bool TryRenew(TimeSpan granted)
    {
        lock (_gate)
        {
            if (Expired() || granted <= TimeSpan.Zero) return false;
            _renewed = _clock.GetTimestamp();
            _lease = granted < _maximumLease ? granted : _maximumLease;
            _hasLease = true;
            return true;
        }
    }

    public bool IsLive
    {
        get { lock (_gate) return _hasLease && !Expired(); }
    }

    private bool Expired() => _expired |= Outside(_started, _lifetime) || _hasLease && Outside(_renewed, _lease);

    private bool Outside(long start, TimeSpan duration)
    {
        var elapsed = _clock.GetElapsedTime(start, _clock.GetTimestamp());
        return elapsed < TimeSpan.Zero || elapsed >= duration;
    }
}
