using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Documents;

public sealed class DocumentAccess(IDomusMindDbContext db, IFamilyAuthorizationService authorization,
    IAuthUserRepository users, IDocumentStorage storage)
{
    internal async Task<MemberId> RequireMemberAsync(Guid familyId, Guid userId, CancellationToken ct, bool requirePilot = true)
    {
        if (!await authorization.CanAccessFamilyAsync(userId, familyId, ct))
            throw new DocumentException(403, "document_access_denied");

        var statuses = await users.GetStatusByIdsAsync([userId], ct);
        if (!statuses.TryGetValue(userId, out var status) || status.IsDisabled)
            throw new DocumentException(403, "document_access_denied");

        var memberId = await Members(familyId).Where(x => x.AuthUserId == userId)
            .Select(x => (MemberId?)x.Id).SingleOrDefaultAsync(ct)
            ?? throw new DocumentException(403, "document_access_denied");

        if (requirePilot && !storage.IsEnabled)
            throw new DocumentException(503, "documents_unavailable");

        return memberId;
    }

    internal IQueryable<HouseholdDocument> Readable(Guid familyId, MemberId memberId) =>
        db.Set<HouseholdDocument>().AsNoTracking()
            .Where(x => x.FamilyId == FamilyId.From(familyId)
                && (x.OwnerId == memberId || x.Grants.Any(grant => grant.MemberId == memberId)));

    internal IQueryable<HouseholdDocument> Owned(Guid familyId, MemberId memberId) =>
        db.Set<HouseholdDocument>().Where(x => x.FamilyId == FamilyId.From(familyId) && x.OwnerId == memberId);

    internal async Task<HashSet<MemberId>> ResolveReadersAsync(Guid familyId,
        IReadOnlyList<Guid>? ids, MemberId owner, CancellationToken ct)
    {
        if (ids is null || ids.Count > 100 || ids.Any(id => id == Guid.Empty || id == owner.Value))
            throw new DocumentException(400, "invalid_document_readers");

        var desired = ids.Select(id => new MemberId(id)).ToHashSet();
        var members = await Members(familyId).Where(x => x.AuthUserId != null && desired.Contains(x.Id))
            .Select(x => new { x.Id, UserId = x.AuthUserId!.Value }).ToListAsync(ct);
        var statuses = await users.GetStatusByIdsAsync(members.Select(x => x.UserId).ToArray(), ct);
        if (members.Count != desired.Count || members.Any(x =>
            !statuses.TryGetValue(x.UserId, out var status) || status.IsDisabled))
            throw new DocumentException(400, "invalid_document_readers");
        return desired;
    }

    private IQueryable<FamilyMember> Members(Guid familyId) => db.Set<Domain.Family.Family>().AsNoTracking()
        .Where(x => x.Id == FamilyId.From(familyId)).SelectMany(x => x.Members);

    internal static DocumentModel Map(HouseholdDocument document, MemberId member)
    {
        var revision = document.Revisions.MaxBy(x => x.Number);
        var canManage = document.OwnerId == member;
        return new DocumentModel(document.Id.Value, document.Title, document.Provenance,
            document.ExternalUrl is null ? "pdf" : "external", "active", document.UpdatedAtUtc,
            document.Version, revision?.Number, revision?.Length, document.ExternalUrl, canManage,
            canManage ? document.Grants.Select(x => x.MemberId.Value).Order().ToArray() : [], document.AssetId,
            CanRevokeTelegramSearch: canManage && document.TelegramGroupSearchAllowed);
    }
}
