namespace DomusMind.Node.Polling;

public sealed class Backoff(TimeSpan baseDelay, TimeSpan cap, Func<double> random)
{
    public TimeSpan Next(int failures) => throw new NotImplementedException();
}
