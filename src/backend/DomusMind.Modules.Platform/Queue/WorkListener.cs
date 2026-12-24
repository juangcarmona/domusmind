using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace DomusMind.Modules.Platform.Queue;

/// <summary>
/// Holds the one dedicated connection that runs <c>LISTEN platform_work</c> (ADR-0018 decision 5) and pulses the
/// <see cref="WorkSignal"/> on every notification. When the connection drops it reconnects with a growing pause and
/// pulses again, so waiters retry and no work queued during the gap is missed. The polling fallback in
/// <see cref="WorkLongPoll"/> covers the time before the first connection.
/// </summary>
internal sealed class WorkListener(
    string connectionString,
    WorkSignal signal,
    IOptions<WorkQueueOptions> options,
    ILogger<WorkListener> logger) : BackgroundService
{
    public const string ApplicationName = "domusmind-platform-listener";
    public const string Channel = "platform_work";

    private volatile bool listening;

    /// <summary>True while the LISTEN connection is open and subscribed.</summary>
    public bool IsListening => listening;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pause = options.Value.ListenerRetryMin;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ListenOnceAsync(() => pause = options.Value.ListenerRetryMin, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "The platform LISTEN connection failed; reconnecting in {Pause}.", pause);
            }
            finally
            {
                listening = false;
            }

            signal.Pulse();
            try
            {
                await Task.Delay(pause, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            pause = TimeSpan.FromTicks(Math.Min(pause.Ticks * 2, options.Value.ListenerRetryMax.Ticks));
        }
    }

    private async Task ListenOnceAsync(Action connected, CancellationToken ct)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            ApplicationName = ApplicationName,
            Pooling = false,
            KeepAlive = 10,
        };
        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        connection.Notification += (_, _) => signal.Pulse();
        await connection.OpenAsync(ct);
        await using (var listen = new NpgsqlCommand($"LISTEN {Channel}", connection))
            await listen.ExecuteNonQueryAsync(ct);

        listening = true;
        connected();
        logger.LogInformation("The platform LISTEN connection is open.");
        signal.Pulse();
        while (true) await connection.WaitAsync(ct);
    }
}
