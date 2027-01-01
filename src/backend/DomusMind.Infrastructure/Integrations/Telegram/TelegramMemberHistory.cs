using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Infrastructure.Persistence.Configurations.Chats;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramMemberHistory(DomusMindDbContext db, TelegramAccess access, IHouseholdReader household,
    TelegramAudiencePolicy audience, IRemovalLedger ledger, TimeProvider clock)
{
    private const string SourceKind = "telegram-history";
    public sealed record Exchange(DateTime SentAtUtc, string Request, string? Answer);
    public sealed record View(Guid PairingId, long Revision, bool CanDelete, bool ManagersCanRead, Exchange[] Exchanges);

    public async Task<View?> ReadAsync(Guid familyId, Guid actor, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var permission = await AuthorizeAsync(familyId, actor, ct);
        if (permission is null) return null;
        var (pairing, participant, children, canDelete) = permission;
        var cutoffs = await RemovalsAsync(ct);
        var turns = db.Set<TelegramConversationTurn>().AsNoTracking()
            .Where(x => x.PairingId == pairing.Id && x.Generation <= pairing.Generation);
        if (participant is not null)
        {
            var start = participant.HistoryStartGeneration ?? pairing.Generation;
            turns = turns.Where(x => x.Generation >= start || participant.HistoryStartGeneration == null
                && x.BindingId == participant.Id && x.BindingRevision == participant.Revision);
            // A disconnected integration cannot prove a continuous roster. Only the original author is known.
            turns = turns.Concat(OtherPairings(pairing).Where(x => x.AuthorPersonId == participant.PersonId));
        }
        else
        {
            var group = turns;
            turns = group.Where(x => false);
            foreach (var child in children)
            {
                var start = child.HistoryStartGeneration ?? pairing.Generation;
                turns = turns.Union(group.Where(x => x.Generation >= start
                    && x.DisclosedChildren != null && x.DisclosedChildren.Contains(child.Id)));
            }
        }
        foreach (var (id, cutoff) in cutoffs)
            turns = turns.Where(x => x.PairingId != id || x.MessageId > cutoff);
        var exchanges = await turns.OrderBy(x => x.MessageId)
            .Select(x => new Exchange(x.SentAtUtc, x.Request, x.Answer)).ToArrayAsync(ct);
        await tx.CommitAsync(ct);
        return new(pairing.Id, pairing.Revision, canDelete, children.Length > 0, exchanges);
    }

    public async Task<bool> DeleteAsync(Guid familyId, Guid actor, Guid pairingId, long revision, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var permission = await AuthorizeAsync(familyId, actor, ct);
        if (permission is not { CanDelete: true } || permission.Pairing.Id != pairingId
            || permission.Pairing.Revision != revision) return false;

        var prior = await OtherPairings(permission.Pairing).Select(x => x.PairingId).Distinct().ToListAsync(ct);
        foreach (var id in prior.Append(pairingId))
            await EraseAsync(id, ct);
        TelegramAccess.Audit(db, pairingId, actor, "history_deleted", clock.GetUtcNow().UtcDateTime);
        // Consume the confirmation even when the stores are empty. A retry must never erase a later exchange.
        await db.Set<TelegramPairingRecord>().Where(x => x.Id == pairingId)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Revision, x => x.Revision + 1), ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    private sealed record Permission(TelegramPairingRecord Pairing, TelegramIdentityBindingRecord? Participant, TelegramIdentityBindingRecord[] Children, bool CanDelete);

    private async Task<Permission?> AuthorizeAsync(Guid familyId, Guid actor, CancellationToken ct)
    {
        var member = await access.RequireMemberAsync(familyId, actor, ct);
        var candidate = await db.Set<TelegramPairingRecord>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.FamilyId == familyId && x.State == "Verified", ct);
        if (candidate is null || !await audience.IsSafeAsync(candidate.Id, ct)) return null;
        var pairing = await db.Set<TelegramPairingRecord>().FromSqlInterpolated($"""
            SELECT * FROM telegram_pairings WHERE id = {candidate.Id} AND revision = {candidate.Revision}
                AND state = 'Verified' FOR UPDATE
            """).AsNoTracking().SingleOrDefaultAsync(ct);
        if (pairing is null) return null;

        var ids = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson)!;
        var roster = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking()
            .Where(x => x.PairingId == pairing.Id && ids.Contains(x.Id) && x.RevokedAtUtc == null).ToListAsync(ct);
        if (roster.Count != ids.Length) return null;
        await TelegramAuthorityRows.LockAsync(db, familyId, roster, [actor, pairing.ManagerUserId], ct);
        member = await access.RequireMemberAsync(familyId, actor, ct);
        var members = await household.GetMembersAsync(familyId, ct);
        if (members is null) return null;
        var children = new List<TelegramIdentityBindingRecord>();
        TelegramIdentityBindingRecord? participant = null;
        var adult = false;
        foreach (var binding in roster)
        {
            var current = await access.RequireMemberAsync(familyId, binding.UserId, ct);
            var person = members.SingleOrDefault(x => x.Id == current.PersonId);
            if (person?.Id != binding.PersonId || person.Role is not ("Adult" or "Child")) return null;
            if (person.Role == "Child") children.Add(binding);
            if (person.Role == "Adult") adult = true;
            if (binding.UserId == actor) participant = binding;
        }

        var disclosed = await db.Set<TelegramMemoryNotice>().Where(x => x.PairingId == pairing.Id
            && x.Generation == pairing.Generation).Select(x => x.DisclosedChildren).SingleOrDefaultAsync(ct);
        var visibleChildren = children.Where(x => disclosed?.Contains(x.Id) == true).ToArray();
        var adultActor = members.Any(x => x.Id == member.PersonId && x.Role == "Adult");
        var canDelete = adultActor && (participant is not null || member.IsManager && !adult && children.Count > 0);
        if (participant is null && (!member.IsManager || visibleChildren.Length == 0 && !canDelete)) return null;
        return new(pairing, participant, visibleChildren, canDelete);
    }

    private IQueryable<TelegramConversationTurn> OtherPairings(TelegramPairingRecord pairing) =>
        db.Set<TelegramConversationTurn>().AsNoTracking().Where(x => x.PairingId != pairing.Id
            && x.FamilyId == pairing.FamilyId && x.BotId == pairing.BotId && x.ChatId == pairing.ChatId);

    internal async Task EraseAsync(Guid pairingId, CancellationToken ct)
    {
        var lastTurn = await db.Set<TelegramConversationTurn>().Where(x => x.PairingId == pairingId)
            .MaxAsync(x => (long?)x.MessageId, ct);
        var lastRecent = await db.Set<TelegramRecentMessage>().Where(x => x.PairingId == pairingId)
            .MaxAsync(x => (long?)x.MessageId, ct);
        var cutoff = Math.Max(lastTurn ?? 0, lastRecent ?? 0);
        if (cutoff <= 0) return;
        await ledger.RecordAsync(new(SourceKind, $"{pairingId:N}/{cutoff}", RemovalReasons.Deleted, true), ct);
        await PurgeAsync(pairingId, cutoff, ct);
    }

    private async Task<Dictionary<Guid, long>> RemovalsAsync(CancellationToken ct)
    {
        var result = new Dictionary<Guid, long>();
        foreach (var record in await ledger.ReadKindAsync(SourceKind, ct))
        {
            var parts = record.SourceId.Split('/');
            var pairing = Guid.ParseExact(parts[0], "N");
            result[pairing] = Math.Max(result.GetValueOrDefault(pairing), long.Parse(parts[1]));
        }
        return result;
    }

    public async Task ReconcileAsync(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        foreach (var (pairing, cutoff) in await RemovalsAsync(ct))
            await PurgeAsync(pairing, cutoff, ct);
        await tx.CommitAsync(ct);
    }

    private async Task PurgeAsync(Guid pairing, long cutoff, CancellationToken ct)
    {
        await db.Set<TelegramConversationTurn>().Where(x => x.PairingId == pairing && x.MessageId <= cutoff)
            .ExecuteDeleteAsync(ct);
        await db.Set<TelegramRecentMessage>().Where(x => x.PairingId == pairing && x.MessageId <= cutoff)
            .ExecuteDeleteAsync(ct);
    }
}
