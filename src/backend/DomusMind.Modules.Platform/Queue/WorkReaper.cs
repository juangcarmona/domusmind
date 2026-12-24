using Microsoft.Extensions.Hosting;

namespace DomusMind.Modules.Platform.Queue;

/// <summary>Red skeleton.</summary>
internal sealed class WorkReaper : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => throw new NotImplementedException();
}
