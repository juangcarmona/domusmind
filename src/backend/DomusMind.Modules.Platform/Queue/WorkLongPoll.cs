using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Queue;

/// <summary>
/// Claims work for a caller that is willing to wait. It claims, and when nothing is queued it waits for a notification
/// from <see cref="WorkListener"/> or the polling interval, whichever comes first, then claims again until the wait ends.
/// </summary>
internal sealed class WorkLongPoll(IServiceScopeFactory scopes, WorkSignal signal, TimeProvider clock, IOptions<WorkQueueOptions> options)
{
    /// <summary>Returns a lease, or null when nothing was queued within <paramref name="wait"/> (capped at the configured maximum).</summary>
    public async Task<WorkLease?> ClaimAsync(string claimedBy, TimeSpan wait, CancellationToken ct)
    {
        var settings = options.Value;
        wait = wait > settings.MaxWait ? settings.MaxWait : wait;
        var started = clock.GetTimestamp();
        while (true)
        {
            var seen = signal.Version;
            using (var scope = scopes.CreateScope())
            {
                var lease = await scope.ServiceProvider.GetRequiredService<WorkQueue>().ClaimAsync(claimedBy, ct);
                if (lease is not null) return lease;
            }

            var remaining = wait - clock.GetElapsedTime(started);
            if (remaining <= TimeSpan.Zero) return null;
            await signal.WaitAsync(seen, remaining < settings.PollInterval ? remaining : settings.PollInterval, ct);
        }
    }
}
