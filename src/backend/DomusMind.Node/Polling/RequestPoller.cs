using System.Text.Json;
using DomusMind.Node.Policy;
using DomusMind.Node.Reporting;
using DomusMind.Node.Telemetry;
using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Polling;

public sealed record PollOutcome(bool Reachable, int Handled);

/// <summary>
/// The ordinary request loop: claim requests from the core, guard and run each one, report the result. The policy is read at
/// every cycle. When the core cannot be reached the loop waits with jittered exponential backoff; nothing listens locally.
/// </summary>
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
    public async Task<PollOutcome> PollOnceAsync(CancellationToken cancellationToken)
    {
        metrics.IncrementPolls();
        metrics.SetCertificateExpiryDays(expiryDays());
        var handled = 0;
        try
        {
            var policy = loadPolicy();
            metrics.SetPolicy(policy.Info);
            var batch = await core.ClaimAsync(cancellationToken);
            metrics.SetCoreReachable(true);
            foreach (var request in batch)
            {
                var result = await handler.ExecuteAsync(request, policy, cancellationToken);
                await core.ReportAsync(result, cancellationToken);
                handled++;
            }

            return new PollOutcome(true, handled);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException
                                       || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            metrics.SetCoreReachable(false);
            NodeLog.PollFailed(logger, ex.GetType().Name);
            return new PollOutcome(false, handled);
        }
        finally
        {
            publishMetrics();
        }
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var failures = 0;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var outcome = await PollOnceAsync(cancellationToken);
                failures = outcome.Reachable ? 0 : failures + 1;
                await delay(outcome.Reachable ? interval : backoff.Next(failures), cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }
}
