using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramAnswerExecution(DomusMindDbContext db, TelegramStreamStore streams,
    TelegramProcessIdentity process, TelegramReadAuthority authority, TelegramInvocationAdmission admission,
    TelegramAnswerProducer producer, ITelegramTransientBodies bodies, TelegramExecutionFinalizer finalizer, TimeProvider clock)
{
    public async Task<bool> ProduceAsync(Guid id, CancellationToken ct)
    {
        var row = await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id
            && x.ProcessOwnerId == process.Id && x.State == "Accepted", ct);
        if (row is null) return false;
        var now = clock.GetUtcNow().UtcDateTime;
        if (row.BodyExpiresAtUtc <= now || row.SourceSentAtUtc.AddMinutes(30) < now)
        { await finalizer.CloseAsync(id, "Skipped", "invocation_expired", ct); return false; }
        var input = bodies.Read(id, "input", row.InputCiphertext, row.BodyExpiresAtUtc);
        if (input is null) { await finalizer.CloseAsync(id, "Failed", "payload_unavailable", ct); return false; }
        var claim = Guid.NewGuid();
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var stream = await streams.LockAsync(row.BotId, ct);
            if (!streams.Owns(stream, process.Id, row.StreamEpoch)) return false;
            var count = await db.Set<TelegramExecutionRecord>().Where(x => x.Id == id && x.State == "Accepted"
                && x.ProcessOwnerId == process.Id && x.Revision == row.Revision)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Producing").SetProperty(x => x.ClaimId, claim)
                    .SetProperty(x => x.ClaimExpiresAtUtc, now.AddMinutes(2)).SetProperty(x => x.Revision, x => x.Revision + 1), ct);
            if (count != 1) return false;
            await tx.CommitAsync(ct);
        }
        using var production = CancellationTokenSource.CreateLinkedTokenSource(ct);
        production.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            var access = await authority.AuthorizeAsync(row.GrantId, row.BindingId, production.Token);
            if (access is null || !await admission.IsCurrentAsync(row, production.Token))
            { await finalizer.CloseAsync(id, "Cancelled", "authorization_revoked", ct); return false; }
            var answer = await producer.ProduceAsync(access, input, production.Token);
            access = await authority.AuthorizeAsync(row.GrantId, row.BindingId, production.Token);
            if (access is null || !await admission.IsCurrentAsync(row, production.Token))
            { await finalizer.CloseAsync(id, "Cancelled", "authorization_revoked", ct); return false; }
            if (!await CommitAsync(row, claim, answer, ct))
            { await finalizer.CloseAsync(id, "Cancelled", "authority_or_claim_changed", ct); return false; }
            bodies.Forget(id, "input"); return true;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception)
        { await finalizer.CloseAsync(id, "Failed", "production_failed", ct); return false; }
    }

    private async Task<bool> CommitAsync(TelegramExecutionRecord expected, Guid claim, TelegramProducedAnswer answer, CancellationToken ct)
    {
        if (answer.Parts.Count is < 1 or > 4 || answer.Parts.Any(x => string.IsNullOrEmpty(x) || x.Length > 3500)) return false;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var stream = await streams.LockAsync(expected.BotId, ct);
        if (!streams.Owns(stream, process.Id, expected.StreamEpoch)) return false;
        var now = clock.GetUtcNow().UtcDateTime;
        var row = await db.Set<TelegramExecutionRecord>().SingleOrDefaultAsync(x => x.Id == expected.Id && x.State == "Producing"
            && x.ProcessOwnerId == process.Id && x.ClaimId == claim && x.ClaimExpiresAtUtc > now && x.BodyExpiresAtUtc > now, ct);
        if (row is null || row.SourceSentAtUtc.AddMinutes(30) < now || !await admission.IsCurrentAsync(row, ct)) return false;
        row.ResultCiphertext = bodies.Protect(row.Id, "result", JsonSerializer.Serialize(answer), row.BodyExpiresAtUtc);
        row.InputCiphertext = null; row.State = "Produced"; row.ClaimId = null; row.ClaimExpiresAtUtc = null; row.Revision++;
        for (var index = 0; index < answer.Parts.Count; index++)
            db.Set<TelegramDeliveryPartRecord>().Add(new() { ExecutionId = row.Id, Index = index });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return true;
    }
}
