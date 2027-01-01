using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Family.Contracts;
using System.Security.Cryptography;
using System.Text.Json;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>Only the confirmed Plan enters the group delivery queue. The private turn stays in Platform.</summary>
internal sealed class ChatPlanNotices(DomusMindDbContext db, TimeProvider clock, IHouseholdReader household, TelegramReadAuthority? authority = null) : IChatPlanNotices
{
    private IQueryable<TelegramPairingRecord> Groups(Guid family) =>
        db.Set<TelegramPairingRecord>().AsNoTracking().Where(pairing => pairing.FamilyId == family && pairing.State == "Verified");

    public async Task<PlanAudience?> GroupAsync(Guid family, CancellationToken ct)
    {
        var groups = await Groups(family).Take(2).ToListAsync(ct);
        if (groups.Count != 1) return null;
        var group = groups[0];
        var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking()
            .Where(grant => grant.PairingId == group.Id && grant.PairingGeneration == group.Generation && grant.RevokedAtUtc == null)
            .ToListAsync(ct);
        var grant = grants.OrderByDescending(row => row.CreatedAtUtc).ThenByDescending(row => row.Id)
            .FirstOrDefault(row => TelegramReadScope.Parse(row)?.Allows("Agenda") == true);
        if (grant is null || grant.ReadTimeZone != (await household.GetSettingsAsync(family, ct))?.TimeZoneId)
            return null;
        if (authority is not null)
        {
            var current = await authority.AuthorizeAsync(grant.Id, null, ct);
            if (current?.Scope.Allows("Agenda") != true) return null;
            return Audience(current.Pairing, current.Grant);
        }
        return Audience(group, grant);
    }

    internal static PlanAudience Audience(TelegramPairingRecord group, TelegramReadGrantRecord grant) =>
        new(group.Id, group.Generation, group.Revision, group.BotId, group.ChatId, group.EvidenceEpoch,
            group.FamilyActionConsentRevision, group.AttestedBindingIdsJson, grant.Id, grant.Revision);

    // Notice-only rows have no callback code. Bind the delivery to the audience that was confirmed.
    internal static string Digest(Guid plan, PlanAudience audience) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            plan, audience.Id, audience.Generation, audience.BotId, audience.ChatId,
            audience.Bindings, audience.GrantId, audience.GrantRevision,
        })));

    internal static bool Matches(TelegramShoppingProposal offer, PlanAudience audience)
    {
        var plan = offer.CreatedPlanId!.Value;
        if (offer.CodeDigest == Digest(plan, audience)) return true;
        // An older notice included the receiver and policy revisions. Accept only an exact match.
        var previous = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { plan, audience }));
        return offer.CodeDigest == Convert.ToHexString(previous);
    }

    public async Task QueueAsync(Guid family, PlanAudience group, Guid plan, CancellationToken ct)
    {
        // Keep the accepted destination even if a concurrent re-pairing happens during Calendar's write.
        // A closed notice-only row has no Telegram requester, callback, or encrypted proposal.
        db.Set<TelegramShoppingProposal>().Add(new()
        {
            Id = plan, OriginExecutionId = plan, DecisionExecutionId = plan, CodeDigest = Digest(plan, group),
            FamilyId = family, PairingId = group.Id, PairingGeneration = group.Generation,
            BotId = group.BotId, ChatId = group.ChatId, StreamEpoch = group.Epoch,
            CreatedPlanId = plan, PlanNoticeRevision = group.ConsentRevision,
            ExpiresAtUtc = clock.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync(ct);
    }
}
