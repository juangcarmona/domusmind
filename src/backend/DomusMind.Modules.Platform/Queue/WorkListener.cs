using Microsoft.Extensions.Hosting;

namespace DomusMind.Modules.Platform.Queue;

/// <summary>Red skeleton.</summary>
internal sealed class WorkListener(string connectionString, WorkSignal signal, Microsoft.Extensions.Options.IOptions<WorkQueueOptions> options, Microsoft.Extensions.Logging.ILogger<WorkListener> logger) : BackgroundService
{
    public bool IsListening => throw new NotImplementedException();
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => throw new NotImplementedException();
}
