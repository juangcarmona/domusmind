using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.BackgroundJobs.Telegram;

public static class TelegramExecutionRetention
{
    private static readonly string[] Terminal = ["Confirmed", "Skipped", "Failed", "Uncertain", "Cancelled"];
    public static async Task RecoverAsync(DomusMindDbContext db, ITelegramTransientBodies bodies,
        long botId, long epoch, CancellationToken ct)
    {
        var interrupted = await db.Set<TelegramExecutionRecord>().Where(x => x.BotId == botId
            && x.StreamEpoch != epoch && !Terminal.Contains(x.State)).ToListAsync(ct);
        foreach (var row in interrupted)
        {
            row.State = row.State == "Sending" ? "Uncertain" : "Failed"; row.Reason = "process_restarted";
            row.InputCiphertext = row.ResultCiphertext = null; row.Revision++; bodies.Forget(row.Id);
        }
        await db.SaveChangesAsync(ct);
    }
    public static async Task PurgeAsync(DomusMindDbContext db, ITelegramTransientBodies bodies,
        DateTime now, CancellationToken ct)
    {
        var expiring = await db.Set<TelegramExecutionRecord>().Where(x => x.BodyExpiresAtUtc <= now
            || Terminal.Contains(x.State)).ToListAsync(ct);
        foreach (var row in expiring)
        {
            if (!Terminal.Contains(row.State)) { row.State = "Failed"; row.Reason = "payload_expired"; }
            row.InputCiphertext = row.ResultCiphertext = null; bodies.Forget(row.Id); row.Revision++;
        }
        await db.SaveChangesAsync(ct);
        await db.Set<TelegramExecutionRecord>().Where(x => x.ReceivedAtUtc <= now.AddDays(-30)).ExecuteDeleteAsync(ct);
        await db.Set<TelegramReadGrantRecord>().Where(x => x.RevokedAtUtc <= now.AddDays(-90)).ExecuteDeleteAsync(ct);
        if (bodies is TelegramTransientBodies memory) memory.SweepExpired();
    }
}
