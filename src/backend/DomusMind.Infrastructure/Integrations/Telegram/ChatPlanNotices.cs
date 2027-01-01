using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>Only the confirmed Plan enters the group delivery queue. The private turn stays in Platform.</summary>
internal sealed class ChatPlanNotices(DomusMindDbContext db, TimeProvider clock) : IChatPlanNotices
{
    private IQueryable<TelegramPairingRecord> Groups(Guid family) =>
        db.Set<TelegramPairingRecord>().AsNoTracking().Where(pairing => pairing.FamilyId == family && pairing.State == "Verified");

    public async Task<Guid?> GroupAsync(Guid family, CancellationToken ct)
    {
        var groups = await Groups(family).Take(2).ToListAsync(ct);
        if (groups.Count != 1) return null;
        var group = groups[0];
        var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking()
            .Where(grant => grant.PairingId == group.Id && grant.PairingGeneration == group.Generation && grant.RevokedAtUtc == null)
            .ToListAsync(ct);
        return grants.Any(grant => TelegramReadScope.Parse(grant)?.Allows("Agenda") == true) ? group.Id : null;
    }

    public async Task QueueAsync(Guid family, Guid group, Guid plan, CancellationToken ct)
    {
        var pairing = await Groups(family).SingleAsync(row => row.Id == group, ct);
        // A closed notice-only row has no Telegram requester, callback, or encrypted proposal.
        db.Set<TelegramShoppingProposal>().Add(new()
        {
            Id = plan, OriginExecutionId = plan, DecisionExecutionId = plan, CodeDigest = plan.ToString("N"),
            FamilyId = family, PairingId = pairing.Id, PairingGeneration = pairing.Generation,
            BotId = pairing.BotId, ChatId = pairing.ChatId, StreamEpoch = pairing.EvidenceEpoch,
            CreatedPlanId = plan, PlanNoticeRevision = pairing.FamilyActionConsentRevision,
            ExpiresAtUtc = clock.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync(ct);
    }
}
