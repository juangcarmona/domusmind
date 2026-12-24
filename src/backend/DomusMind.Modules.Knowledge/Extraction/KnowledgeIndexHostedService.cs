using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Knowledge.Extraction;

/// <summary>
/// Drains the index queue one document at a time. Without a wired <see cref="IIndexJobQueue"/> there is nothing to drain
/// and the service ends after saying so once: the platform-queue adapter is a recorded gap of the #448 evidence.
/// </summary>
internal sealed partial class KnowledgeIndexHostedService(
    IServiceScopeFactory scopes, IOptions<KnowledgeOptions> options, ILogger<KnowledgeIndexHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                if (scope.ServiceProvider.GetService<IIndexJobQueue>() is null or UnwiredIndexJobQueue)
                {
                    LogNoQueue(logger);
                    return;
                }

                var worked = await scope.ServiceProvider.GetRequiredService<KnowledgeIndexWorker>().RunOnceAsync(stoppingToken);
                if (!worked) await Task.Delay(options.Value.IdleDelay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                LogRunFailed(logger, exception);
                await Task.Delay(options.Value.IdleDelay, stoppingToken);
            }
        }
    }

    [LoggerMessage(EventId = 4801, Level = LogLevel.Information, Message = "Knowledge indexing has no job queue registered; the index worker is idle.")]
    private static partial void LogNoQueue(ILogger logger);

    [LoggerMessage(EventId = 4802, Level = LogLevel.Error, Message = "The knowledge index worker failed a run and will try again.")]
    private static partial void LogRunFailed(ILogger logger, Exception exception);
}
