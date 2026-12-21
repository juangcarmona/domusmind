using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DomusMind.Infrastructure.BackgroundJobs.Telegram;

public static class TelegramIdentityRetention
{
    public static async Task PurgeAsync(DomusMindDbContext db, DateTime now, CancellationToken ct)
    {
        var cutoff = now.AddDays(-90);
        await db.Set<TelegramDocumentImportRecord>().Where(x => x.ExpiresAtUtc <= now && x.State == "Sending")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, "ReceiptUncertain"), ct);
        await db.Set<TelegramDocumentImportRecord>().Where(x => x.ExpiresAtUtc <= now
                && (x.State == "Pending" || x.State == "Saving" || x.State == "Stored"))
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, x => x.DocumentId == null ? "Expired" : "ReceiptSuppressed")
                .SetProperty(x => x.Payload, (byte[]?)null), ct);
        await db.Set<TelegramDocumentImportRecord>().Where(x => x.CapturedAtUtc <= cutoff).ExecuteDeleteAsync(ct);
        await db.Set<TelegramBindingChallengeRecord>()
            .Where(x => x.ExpiresAtUtc <= now || x.IsClosed).ExecuteDeleteAsync(ct);
        await db.Set<TelegramSecurityAuditRecord>().Where(a => a.JobId == null && (
            db.Set<TelegramPairingRecord>().Any(p => p.Id == a.PairingId && p.RevokedAtUtc <= cutoff)
            || db.Set<TelegramIdentityBindingRecord>().Any(b => b.Id == a.BindingId && b.RevokedAtUtc <= cutoff)))
            .ExecuteDeleteAsync(ct);
        await db.Set<TelegramIdentityBindingRecord>().Where(b => b.RevokedAtUtc <= cutoff
            && !db.Set<TelegramSecurityAuditRecord>().Any(a => a.BindingId == b.Id)).ExecuteDeleteAsync(ct);
        await db.Set<TelegramPairingRecord>().Where(p => p.RevokedAtUtc <= cutoff
            && !db.Set<TelegramIdentityBindingRecord>().Any(b => b.PairingId == p.Id)
            && !db.Set<TelegramSecurityAuditRecord>().Any(a => a.PairingId == p.Id && a.JobId == null)
            && !db.Set<TelegramBindingChallengeRecord>().Any(c => c.PairingId == p.Id)
            && !db.Set<TelegramReadGrantRecord>().Any(g => g.PairingId == p.Id)).ExecuteDeleteAsync(ct);
    }
}

public sealed class TelegramIdentityRetentionWorker(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<TelegramIdentityRetentionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await TelegramExecutionRetention.PurgeAsync(scope.ServiceProvider.GetRequiredService<DomusMindDbContext>(),
                    scope.ServiceProvider.GetRequiredService<ITelegramTransientBodies>(), clock.GetUtcNow().UtcDateTime, stoppingToken);
                await TelegramIdentityRetention.PurgeAsync(scope.ServiceProvider.GetRequiredService<DomusMindDbContext>(),
                    clock.GetUtcNow().UtcDateTime, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception error)
            {
                logger.LogWarning("Telegram identity retention sweep failed ({Category}).", error.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
