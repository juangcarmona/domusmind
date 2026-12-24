namespace DomusMind.Node.Polling;

/// <summary>Exponential delay after consecutive failures, capped, with jitter between half and all of the ceiling.</summary>
public sealed class Backoff(TimeSpan baseDelay, TimeSpan cap, Func<double> random)
{
    private const int MaxDoublings = 30;

    public TimeSpan Next(int failures)
    {
        if (failures <= 0)
        {
            return TimeSpan.Zero;
        }

        var ceiling = Math.Min(cap.TotalSeconds, baseDelay.TotalSeconds * Math.Pow(2, Math.Min(failures - 1, MaxDoublings)));
        return TimeSpan.FromSeconds(ceiling * (0.5 + (0.5 * random())));
    }
}
