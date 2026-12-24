using DomusMind.Node.Policy;
using DomusMind.Node.Reporting;
using DomusMind.Node.Telemetry;
using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Polling;

public sealed record PollOutcome(bool Reachable, int Handled);

public sealed class RequestPoller(
    CoreClient core,
    Func<PolicyState> loadPolicy,
    IRequestHandler handler,
    NodeMetrics metrics,
    Backoff backoff,
    TimeSpan interval,
    Func<TimeSpan, CancellationToken, Task> delay,
    Func<double> expiryDays,
    Action publishMetrics,
    ILogger logger)
{
    public Task<PollOutcome> PollOnceAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task RunAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}
