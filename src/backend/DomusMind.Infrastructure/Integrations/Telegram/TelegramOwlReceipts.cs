using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Lists;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramOwlReceipt
{
    public Guid ExecutionId { get; set; }
    public Guid TurnId { get; set; }
    public string Outcome { get; set; } = "";
    public Guid? ResourceId { get; set; }
    public string? ResourceName { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? AcknowledgedAtUtc { get; set; }
    public bool Closed { get; set; }
}

internal sealed class TelegramOwlReceiptConfiguration : IEntityTypeConfiguration<TelegramOwlReceipt>
{
    public void Configure(EntityTypeBuilder<TelegramOwlReceipt> builder)
    {
        builder.ToTable("telegram_owl_receipts");
        builder.HasKey(x => x.ExecutionId);
        builder.Property(x => x.ExecutionId).HasColumnName("execution_id").ValueGeneratedNever();
        builder.Property(x => x.TurnId).HasColumnName("turn_id");
        builder.Property(x => x.Outcome).HasColumnName("outcome").HasMaxLength(24);
        builder.Property(x => x.ResourceId).HasColumnName("resource_id");
        builder.Property(x => x.ResourceName).HasColumnName("resource_name").HasMaxLength(200);
        builder.Property(x => x.ExpiresAtUtc).HasColumnName("expires_at_utc");
        builder.Property(x => x.AcknowledgedAtUtc).HasColumnName("acknowledged_at_utc");
        builder.Property(x => x.Closed).HasColumnName("closed");
        builder.HasIndex(x => new { x.Closed, x.ExpiresAtUtc });
        builder.HasOne<TelegramExecutionRecord>().WithOne().HasForeignKey<TelegramOwlReceipt>(x => x.ExecutionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class TelegramOwlReceipts(DomusMindDbContext db, TimeProvider clock, TelegramShoppingAuthority actions,
    TelegramReadAuthority reads, TelegramProcessIdentity process, ITelegramOwlCoordinator? owl = null)
{
    public bool Enabled => owl is not null;

    public void Record(Guid executionId, TelegramOwlCompletion completion) =>
        db.Set<TelegramOwlReceipt>().Add(new()
        {
            ExecutionId = executionId, TurnId = completion.TurnId, Outcome = completion.Outcome,
            ResourceId = completion.ResourceId, ResourceName = completion.ResourceName,
            ExpiresAtUtc = completion.StartedAtUtc.AddMinutes(10),
        });

    public async Task<bool> IsShoppingReplyAsync(Guid id, CancellationToken ct) =>
        await db.Set<TelegramOwlReceipt>().AnyAsync(r => r.ExecutionId == id && r.ResourceId != null, ct);

    public Task<bool> KnowsShoppingResourceAsync(TelegramExecutionRecord actor, Guid resourceId, CancellationToken ct) =>
        (from receipt in db.Set<TelegramOwlReceipt>().AsNoTracking()
         join source in db.Set<TelegramExecutionRecord>().AsNoTracking() on receipt.ExecutionId equals source.Id
         where receipt.ResourceId == resourceId && receipt.AcknowledgedAtUtc != null
             && source.FamilyId == actor.FamilyId && source.PairingId == actor.PairingId && source.BindingId == actor.BindingId
             && source.BindingRevision == actor.BindingRevision && source.PairingGeneration == actor.PairingGeneration
         select receipt.ExecutionId).AnyAsync(ct);

    public async Task<bool> HasUnacknowledgedFocusAsync(TelegramExecutionRecord actor, CancellationToken ct)
    {
        // Closed receipts retain the distinction between an acknowledged and an expired effect.
        // A later confirmed shopping selection supersedes a gap from an earlier turn.
        var latest = await (from receipt in db.Set<TelegramOwlReceipt>().AsNoTracking()
            join source in db.Set<TelegramExecutionRecord>().AsNoTracking() on receipt.ExecutionId equals source.Id
            where source.PairingId == actor.PairingId && source.BindingId == actor.BindingId
                && source.BindingRevision == actor.BindingRevision && source.PairingGeneration == actor.PairingGeneration
                && receipt.ResourceId != null && (receipt.Outcome == "applied" || receipt.Outcome == "read")
            orderby receipt.ExpiresAtUtc descending, source.UpdateId descending
            select new { receipt.AcknowledgedAtUtc }).FirstOrDefaultAsync(ct);
        return latest is { AcknowledgedAtUtc: null };
    }

    public async Task<bool> ReconcileAsync(TelegramExecutionRecord? actor, CancellationToken ct)
    {
        if (owl is null) return true;
        var now = clock.GetUtcNow().UtcDateTime;
        var pending = from receipt in db.Set<TelegramOwlReceipt>().AsNoTracking()
            join source in db.Set<TelegramExecutionRecord>().AsNoTracking() on receipt.ExecutionId equals source.Id
            where !receipt.Closed && (actor == null ||
                (receipt.ResourceId != null || receipt.Outcome == "target_unavailable")
                && source.PairingId == actor.PairingId && source.BindingId == actor.BindingId
                && source.BindingRevision == actor.BindingRevision && source.PairingGeneration == actor.PairingGeneration)
            orderby source.ReceivedAtUtc, source.UpdateId
            select new { receipt, source };
        var rows = await pending.Take(actor is null ? 2 : 5).ToListAsync(ct);
        var all = true;
        foreach (var row in rows)
        {
            var receipt = row.receipt;
            if (receipt.ExpiresAtUtc <= now)
            {
                await CloseAsync(receipt.ExecutionId, null, ct);
                continue;
            }

            var subject = TelegramOwlSubject.From(row.source);
            if (!await CanAcknowledgeAsync(row.source, receipt, ct)
                || !await owl.AcknowledgeAsync(subject, receipt.TurnId, receipt.ExecutionId, receipt.Outcome,
                    receipt.ResourceId, receipt.ResourceName, ct))
            {
                all = false;
                if (actor is not null) return false;
                continue;
            }
            await CloseAsync(receipt.ExecutionId, clock.GetUtcNow().UtcDateTime, ct);
        }

        return all && (actor is null || rows.Count < 5 || !await pending.AnyAsync(ct));
    }

    private Task<int> CloseAsync(Guid id, DateTime? acknowledgedAt, CancellationToken ct) =>
        db.Set<TelegramOwlReceipt>().Where(r => r.ExecutionId == id && !r.Closed).ExecuteUpdateAsync(setters =>
            setters.SetProperty(r => r.Closed, true).SetProperty(r => r.AcknowledgedAtUtc, acknowledgedAt), ct);

    private async Task<bool> CanAcknowledgeAsync(TelegramExecutionRecord source, TelegramOwlReceipt receipt, CancellationToken ct)
    {
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == source.PairingId && x.FamilyId == source.FamilyId && x.Generation == source.PairingGeneration && x.State == "Verified", ct);
        var now = clock.GetUtcNow().UtcDateTime;
        if (pairing is null || !await db.Set<TelegramStreamRecord>().AnyAsync(stream => stream.BotId == source.BotId
            && stream.OwnerId == process.Id && stream.Epoch == pairing.EvidenceEpoch && stream.IsContinuous
            && stream.LeaseExpiresAtUtc > now && stream.LastPollAtUtc >= now.AddMinutes(-1), ct)) return false;
        // The committed receipt can cross a receiver restart, after checking the new live epoch.
        source.StreamEpoch = pairing.EvidenceEpoch;
        if (source.IsShoppingAction)
        {
            if (await actions.CurrentAsync(source, true, ct) is null) return false;
        }
        else if (await reads.AuthorizeAsync(source.GrantId, source.BindingId, ct) is not { } read
            || read.Grant.Revision != source.GrantRevision || read.Pairing.EvidenceEpoch != source.StreamEpoch
            || !await db.Set<TelegramIdentityBindingRecord>().AnyAsync(b => b.Id == source.BindingId
                && b.Revision == source.BindingRevision && b.RevokedAtUtc == null, ct)) return false;

        if (receipt.ResourceId is not { } id) return true;
        if (receipt.Outcome == "read")
        {
            var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking().Where(grant =>
                grant.PairingId == source.PairingId && grant.FamilyId == source.FamilyId && grant.PairingGeneration == source.PairingGeneration
                && grant.RevokedAtUtc == null && (grant.ExpiresAtUtc == null || grant.ExpiresAtUtc > now)).ToListAsync(ct);
            var allowed = false;
            foreach (var grant in grants)
            {
                if (TelegramReadScope.Parse(grant) is not { } scope || !scope.Allows("Lists")
                    || !scope.AllSharedResources && !scope.ResourceIds.Contains(id)) continue;
                if (await reads.AuthorizeAsync(grant.Id, source.BindingId, ct) is not { } current
                    || current.Pairing.EvidenceEpoch != source.StreamEpoch || current.Grant.Revision != grant.Revision) continue;
                allowed = true;
                break;
            }
            if (!allowed) return false;
        }
        return await db.Set<SharedList>().ForHouseholdGroup(FamilyId.From(source.FamilyId)).OfShoppingKind()
            .AnyAsync(list => list.Id == ListId.From(id) && !list.IsArchived, ct);
    }
}
