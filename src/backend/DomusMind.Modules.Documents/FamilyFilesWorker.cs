using DomusMind.Modules.Family.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DomusMind.Modules.Documents;

internal sealed class FamilyFilesWorker(
    FamilyFilesLocation location, IServiceScopeFactory scopes, ILogger<FamilyFilesWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var members = await scope.ServiceProvider.GetRequiredService<IHouseholdFileMembers>().ListAsync(stoppingToken);
                lock (location.Gate)
                {
                    if (location.Prepare() is not { } users)
                        continue;
                    foreach (var member in members)
                    {
                        stoppingToken.ThrowIfCancellationRequested();
                        try { FamilyFileLayout.ReconcileMember(users, member); }
                        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                        {
                            logger.LogWarning("A household member directory could not be reconciled.");
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning("Family file reconciliation is unavailable."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
