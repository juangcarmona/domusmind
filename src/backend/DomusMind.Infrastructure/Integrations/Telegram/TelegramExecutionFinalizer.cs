using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramExecutionFinalizer(DomusMindDbContext db, ITelegramTransientBodies bodies)
{
    public static readonly string[] Terminal = ["Confirmed", "Skipped", "Failed", "Uncertain", "Cancelled"];

    /// <summary>
    /// A publication that quiet hours stop before any part of it was sent runs again when they end, from the information
    /// of that moment. Its result is discarded and its occurrence is open again. A partial one is not repeated.
    /// </summary>
    public async Task WaitOrSkipAsync(TelegramExecutionRecord execution, string reason, Guid? claim, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var row = await db.Set<TelegramExecutionRecord>().FromSqlInterpolated(
                $"SELECT * FROM telegram_executions WHERE id = {execution.Id} FOR UPDATE").AsNoTracking().SingleOrDefaultAsync(ct);
            if (reason == TelegramPublicationPolicy.QuietHoursStarted && row is { JobId: { } job, ScheduledLocalDate: { } date }
                && !Terminal.Contains(row.State) && row.ClaimId == claim
                && !await db.Set<TelegramDeliveryPartRecord>().AnyAsync(x => x.ExecutionId == row.Id
                    && x.State != "Pending" && x.State != "Sending", ct)
                && await db.Set<TelegramPublicationJobRecord>().Where(x => x.Id == job && x.Revision == row.JobRevision
                        && x.LocalDateFence == date && x.RetryDate != date && x.ActiveExecutionId == row.Id)
                    .ExecuteUpdateAsync(set => set.SetProperty(x => x.LocalDateFence, date.AddDays(-1))
                        .SetProperty(x => x.ActiveExecutionId, (Guid?)null).SetProperty(x => x.LastExecutionId, (Guid?)null), ct) == 1)
            {
                await db.Set<TelegramDeliveryPartRecord>().Where(x => x.ExecutionId == row.Id).ExecuteDeleteAsync(ct);
                await db.Set<TelegramExecutionRecord>().Where(x => x.Id == row.Id).ExecuteDeleteAsync(ct);
                await tx.CommitAsync(ct);
                bodies.Forget(row.Id);
                return;
            }
        }
        await CloseAsync(execution.Id, "Skipped", reason, ct, sendNotAttempted: claim is not null);
    }

    public async Task CloseAsync(Guid id, string state, string reason, CancellationToken ct, bool sendNotAttempted = false)
    {
        db.ChangeTracker.Clear();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await db.Set<TelegramExecutionRecord>().FromSqlInterpolated(
            $"SELECT * FROM telegram_executions WHERE id = {id} FOR UPDATE").SingleOrDefaultAsync(ct);
        if (row is null || Terminal.Contains(row.State)) { bodies.Forget(id); return; }
        var sending = await db.Set<TelegramDeliveryPartRecord>().Where(x => x.ExecutionId == id && x.State == "Sending").ToListAsync(ct);
        foreach (var part in sending) { part.State = sendNotAttempted ? "Cancelled" : "Uncertain"; part.Reason = reason; part.KeyboardCiphertext = null; part.Revision++; }
        await db.Set<TelegramDeliveryPartRecord>().Where(x => x.ExecutionId == id && x.State == "Pending")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Cancelled").SetProperty(x => x.Reason, reason)
                .SetProperty(x => x.KeyboardCiphertext, (byte[]?)null)
                .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
        var partial = await db.Set<TelegramDeliveryPartRecord>().AnyAsync(x => x.ExecutionId == id && x.State == "Confirmed", ct);
        row.State = sending.Count > 0 && !sendNotAttempted ? "Uncertain" : partial && state is "Cancelled" or "Skipped" ? "Skipped" : state;
        row.Reason = partial && row.State == "Uncertain" ? "partial_uncertain"
            : partial && row.State == "Failed" ? "partial_failed" : partial && row.State == "Skipped" ? "partial_policy" : reason;
        row.InputCiphertext = row.ResultCiphertext = null; row.ClaimId = null; row.ClaimExpiresAtUtc = null; row.Revision++;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); bodies.Forget(id);
    }
}
