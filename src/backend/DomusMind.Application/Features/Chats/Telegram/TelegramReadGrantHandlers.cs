using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class CreateTelegramReadGrantHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramAudiencePolicy audience, TelegramReadDisclosurePolicy disclosures, TelegramReadResources resources, TimeProvider clock)
    : ICommandHandler<CreateTelegramReadGrantCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(CreateTelegramReadGrantCommand command, CancellationToken ct)
    {
        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        var p = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(
            x => x.FamilyId == command.FamilyId && x.State == "Verified", ct)
            ?? throw new TelegramOperationException("audience_unverified");
        var request = command.Request;
        if (!request.AcknowledgeExternalProcessing || request.ExpiryDays is < 1 or > 30
            || request.Capabilities is null || request.ResourceIds is null || request.ReadTimeZone is null
            || request.ResourceIds.Count > 100 || request.ResourceIds.Any(x => x == Guid.Empty)
            || request.AllSharedResources && request.ResourceIds.Count != 0)
            throw new TelegramOperationException("read_scope_invalid");
        var now = clock.GetUtcNow().UtcDateTime;
        var grant = new TelegramReadGrantRecord { Id = Guid.NewGuid(), PairingId = p.Id, FamilyId = p.FamilyId,
            AuthorizerUserId = command.UserId, PairingGeneration = p.Generation,
            CapabilitiesJson = JsonSerializer.Serialize(request.Capabilities),
            ResourceIdsJson = JsonSerializer.Serialize(request.AllSharedResources ? ["*"] : request.ResourceIds.Select(x => x.ToString()).ToArray()),
            ReadTimeZone = request.ReadTimeZone, AllowInference = request.AllowInference, CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(request.ExpiryDays), DisclosedRouteRevision = request.DisclosureRevision,
            DisclosedHerdRevision = request.HerdDisclosureRevision };
        var scope = TelegramReadScope.Parse(grant);
        if (scope is null || !await resources.IsValidAsync(p.FamilyId, scope, ct))
            throw new TelegramOperationException("read_scope_invalid");
        var disclosure = await disclosures.ReadAsync(p.FamilyId, ct);
        if (request.DisclosureRevision != disclosure.Model.Revision
            || request.AllowInference && disclosure.Route.Targets.Count == 0
            || request.HerdDisclosureRevision is not null &&
                (request.HerdDisclosureRevision != disclosure.Model.HerdDisclosureRevision
                    || !scope.Allows("Agenda") && !scope.Allows("Lists")))
            throw new TelegramOperationException("disclosures_changed");
        if (disclosure.Model.InboxCaptureUrl is null) throw new TelegramOperationException("application_url_required");
        if (await db.Set<TelegramReadGrantRecord>().AnyAsync(x => x.PairingId == p.Id && x.RevokedAtUtc == null && x.ExpiresAtUtc != null, ct))
            throw new TelegramOperationException("revoke_existing_grant_first");
        if (!await audience.IsSafeAsync(p.Id, ct)) throw new TelegramOperationException("audience_unverified");
        // Serialize issuance with concurrent local pairing invalidation in the same EF save transaction.
        db.Set<TelegramPairingRecord>().Attach(p); p.Revision++;
        db.Set<TelegramReadGrantRecord>().Add(grant);
        db.Set<TelegramSecurityAuditRecord>().Add(new() { Id = Guid.NewGuid(), PairingId = p.Id,
            GrantId = grant.Id, ActorUserId = command.UserId, Action = "grant_issued", AtUtc = now });
        await TelegramAccess.SaveAsync(db, ct);
        return new(grant.Id, "Granted");
    }
}

public sealed class RevokeTelegramReadGrantHandler(IDomusMindDbContext db, TelegramAccess access, TimeProvider clock)
    : ICommandHandler<RevokeTelegramReadGrantCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(RevokeTelegramReadGrantCommand command, CancellationToken ct)
    {
        await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
        var grant = await db.Set<TelegramReadGrantRecord>().SingleOrDefaultAsync(x => x.FamilyId == command.FamilyId
            && x.RevokedAtUtc == null && x.ExpiresAtUtc != null, ct) ?? throw new TelegramOperationException("grant_not_found");
        grant.RevokedAtUtc = clock.GetUtcNow().UtcDateTime; grant.Revision++;
        db.Set<TelegramSecurityAuditRecord>().Add(new() { Id = Guid.NewGuid(), PairingId = grant.PairingId,
            GrantId = grant.Id, ActorUserId = command.UserId, Action = "grant_revoked", AtUtc = grant.RevokedAtUtc.Value });
        await TelegramAccess.SaveAsync(db, ct); return new(grant.Id, "Revoked");
    }
}

public sealed class GetTelegramReadSettingsHandler(IDomusMindDbContext db, TelegramAccess access,
    TelegramReadDisclosurePolicy disclosures, TimeProvider clock) : IQueryHandler<GetTelegramReadSettingsQuery, TelegramReadSettings>
{
    public async Task<TelegramReadSettings> Handle(GetTelegramReadSettingsQuery query, CancellationToken ct)
    {
        var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        var disclosure = await disclosures.ReadAsync(query.FamilyId, ct);
        var p = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.FamilyId == query.FamilyId && x.State != "Revoked", ct);
        var grant = p is null ? null : await db.Set<TelegramReadGrantRecord>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.PairingId == p.Id && x.RevokedAtUtc == null && x.ExpiresAtUtc != null, ct);
        if (grant is null) return new(member.IsManager, disclosure.Model, null);
        var scope = TelegramReadScope.Parse(grant);
        var reason = grant.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime ? "grant_expired"
            : p!.State != "Verified" || p.Generation != grant.PairingGeneration ? "audience_unverified"
            : grant.DisclosedRouteRevision != disclosure.Model.Revision ? "disclosures_changed"
            : scope is null ? "read_scope_invalid" : null;
        try { await access.RequireManagerAsync(query.FamilyId, grant.AuthorizerUserId, ct); }
        catch (UnauthorizedAccessException) { reason = "authorization_revoked"; }
        return new(member.IsManager, disclosure.Model, new(grant.Id, scope?.Capabilities ?? [],
            scope?.AllSharedResources ?? false, scope?.ResourceIds ?? [], grant.ReadTimeZone, grant.AllowInference,
            grant.ExpiresAtUtc!.Value, reason is null, reason,
            grant.DisclosedHerdRevision is not null && grant.DisclosedHerdRevision == disclosure.Model.HerdDisclosureRevision));
    }
}
