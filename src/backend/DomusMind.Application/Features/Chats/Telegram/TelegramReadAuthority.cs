using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Assistant;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record AuthorizedTelegramRead(TelegramPairingRecord Pairing, TelegramReadGrantRecord Grant,
    TelegramReadScope Scope, AssistantProviderRoute Route, string RouteFingerprint, string? RequesterName, bool AllowsHerd = false, Guid? RequesterUserId = null);

public sealed class TelegramReadAuthority(IDomusMindDbContext db, TelegramAccess access,
    TelegramAudiencePolicy audience, TelegramReadDisclosurePolicy disclosures, TimeProvider clock)
{
    public async Task<AuthorizedTelegramRead?> AuthorizeAsync(Guid grantId, Guid? bindingId, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var grant = await db.Set<TelegramReadGrantRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == grantId
            && x.RevokedAtUtc == null && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now), ct);
        if (grant is null || grant.CreatedAtUtc > now || grant.ExpiresAtUtc is { } expiry &&
            (expiry < grant.CreatedAtUtc.AddDays(1) || expiry > grant.CreatedAtUtc.AddDays(30))) return null;
        var p = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == grant.PairingId
            && x.State == "Verified" && x.Generation == grant.PairingGeneration && x.FamilyId == grant.FamilyId, ct);
        var scope = TelegramReadScope.Parse(grant);
        if (p is null || scope is null) return null;
        if (grant.ExpiresAtUtc is null && grant.ReadTimeZone !=
            await db.Set<Domain.Family.Family>().Where(x => x.Id == FamilyId.From(grant.FamilyId))
                .Select(x => x.TimeZoneId).SingleOrDefaultAsync(ct)) return null;
        string? requester = null; Guid? requesterUser = null;
        try
        {
            await access.RequireManagerAsync(grant.FamilyId, grant.AuthorizerUserId, ct);
            if (bindingId is not null)
            {
                var binding = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == bindingId
                    && x.PairingId == p.Id && x.FamilyId == p.FamilyId && x.BotId == p.BotId && x.RevokedAtUtc == null, ct);
                if (binding is null) return null;
                var person = await access.RequireMemberAsync(p.FamilyId, binding.UserId, ct);
                if (person.PersonId != binding.PersonId) return null;
                requester = await db.Set<Domain.Family.Family>().AsNoTracking().Where(x => x.Id == FamilyId.From(p.FamilyId))
                    .SelectMany(x => x.Members).Where(x => x.Id == MemberId.From(binding.PersonId))
                    .Select(x => x.Name.Value).SingleOrDefaultAsync(ct);
                if (requester is null) return null;
                requesterUser = binding.UserId;
            }
            if (!await audience.IsSafeAsync(p.Id, ct)) return null;
        }
        catch (UnauthorizedAccessException) { return null; }
        var disclosure = await disclosures.ReadAsync(p.FamilyId, ct);
        if (grant.DisclosedRouteRevision != disclosure.Model.Revision || disclosure.Model.InboxCaptureUrl is null) return null;
        if (!await db.Set<TelegramReadGrantRecord>().AnyAsync(x => x.Id == grant.Id && x.Revision == grant.Revision
            && x.RevokedAtUtc == null && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > clock.GetUtcNow().UtcDateTime), ct)) return null;
        if (!await db.Set<TelegramPairingRecord>().AnyAsync(x => x.Id == p.Id && x.State == "Verified"
            && x.Generation == p.Generation && x.Revision == p.Revision && x.EvidenceEpoch == p.EvidenceEpoch, ct)) return null;
        return new(p, grant, scope, disclosure.Route, disclosure.Fingerprint, requester,
            grant.DisclosedHerdRevision is not null && grant.DisclosedHerdRevision == disclosure.Model.HerdDisclosureRevision, requesterUser);
    }
}
