using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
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

    public async Task<bool> IsImportReceiptCurrentAsync(Guid familyId, Guid documentId, Guid creatorId,
        IReadOnlyList<Guid> readers, bool shared, CancellationToken ct)
    {
        var id = new DocumentId(documentId);
        if (!await Active(familyId).AnyAsync(document => document.Id == id && document.OwnerId == new MemberId(creatorId), ct))
            return false;
        foreach (var reader in shared ? readers : new[] { creatorId })
            if (!await Readable(familyId, new MemberId(reader)).AnyAsync(document => document.Id == id, ct)) return false;
        return true;
    }

    internal IQueryable<HouseholdDocument> Active(Guid familyId)
    {
        var deleted = storage.DeletedDocuments(familyId).Select(id => new DocumentId(id)).ToArray();
        return db.Set<HouseholdDocument>().Where(x => x.FamilyId == FamilyId.From(familyId)
            && x.DeletedAtUtc == null && !deleted.Contains(x.Id));
    }

    internal IQueryable<HouseholdDocument> Readable(Guid familyId, MemberId memberId)
    {
        var managers = Members(familyId).Where(member => member.Id == memberId && member.IsManager && member.Role == MemberRole.Adult);
        var query = Active(familyId).AsNoTracking().Where(x => !x.IsFamilyDocument && x.OwnerId == memberId
            || x.IsFamilyDocument && (x.ShareWithWholeFamily || managers.Any())
            || x.Grants.Any(grant => grant.MemberId == memberId));
        foreach (var snapshot in storage.AccessSnapshots(familyId))
        {
            var id = new DocumentId(snapshot.DocumentId);
            var allowed = snapshot.WholeFamily || snapshot.ReaderIds.Contains(memberId.Value);
            query = query.Where(document => document.Id != id || !document.IsFamilyDocument && document.OwnerId == memberId
                || document.IsFamilyDocument && managers.Any()
                || allowed && document.Version >= snapshot.MinimumDatabaseVersion);
        }
        return query;
    }

    internal IQueryable<HouseholdDocument> ApplyGroupRestrictions(IQueryable<HouseholdDocument> query,
        Guid familyId, MemberId[] roster)
    {
        var members = Members(familyId);
        foreach (var snapshot in storage.AccessSnapshots(familyId))
        {
            var id = new DocumentId(snapshot.DocumentId);
            var readers = snapshot.ReaderIds.Select(member => new MemberId(member)).ToArray();
            query = query.Where(document => document.Id != id || snapshot.AllowGroupSearch
                && document.Version >= snapshot.MinimumDatabaseVersion
                && (snapshot.WholeFamily || members.Count(member => roster.Contains(member.Id)
                    && (!document.IsFamilyDocument && member.Id == document.OwnerId || document.IsFamilyDocument && member.IsManager && member.Role == MemberRole.Adult
                        || readers.Contains(member.Id))) == roster.Length));
        }
        return query;
    }

    internal DocumentModel ApplyRecoveryPolicy(Guid familyId, DocumentModel model)
    {
        var snapshot = storage.AccessSnapshots(familyId).SingleOrDefault(item => item.DocumentId == model.Id);
        if (snapshot is null) return model;
        var current = model.Version >= snapshot.MinimumDatabaseVersion;
        var readers = !model.CanManage || !current ? []
            : model.ShareWithWholeFamily ? snapshot.ReaderIds
            : model.ReaderIds.Where(snapshot.ReaderIds.Contains).ToArray();
        if (snapshot.WholeFamily && current) readers = model.ReaderIds.ToArray();
        return model with
        {
            ShareWithWholeFamily = current && model.ShareWithWholeFamily && snapshot.WholeFamily,
            ReaderIds = readers,
            CanRevokeTelegramSearch = model.CanRevokeTelegramSearch && snapshot.AllowGroupSearch,
        };
    }

    internal bool SnapshotAllows(HouseholdDocument document, MemberId member)
    {
        var snapshot = storage.AccessSnapshots(document.FamilyId.Value).SingleOrDefault(item => item.DocumentId == document.Id.Value);
        return snapshot is null || document.Version >= snapshot.MinimumDatabaseVersion
            && (snapshot.WholeFamily || snapshot.ReaderIds.Contains(member.Value));
    }

    internal IQueryable<HouseholdDocument> Owned(Guid familyId, MemberId memberId) =>
        Active(familyId).Where(x => x.OwnerId == memberId);

    internal IQueryable<HouseholdDocument> Administrable(Guid familyId, MemberId memberId)
    {
        var managers = Members(familyId).Where(member => member.Id == memberId && member.IsManager && member.Role == MemberRole.Adult);
        return Active(familyId).Where(x => x.IsFamilyDocument ? managers.Any() : x.OwnerId == memberId).AsTracking();
    }

    internal Task<bool> IsManagerAsync(Guid familyId, MemberId memberId, CancellationToken ct) =>
        Members(familyId).AnyAsync(member => member.Id == memberId && member.IsManager && member.Role == MemberRole.Adult, ct);

    internal async Task<HashSet<MemberId>> ResolveReadersAsync(Guid familyId,
        IReadOnlyList<Guid>? ids, MemberId? owner, CancellationToken ct)
    {
        if (ids is null || ids.Count > 100 || ids.Any(id => id == Guid.Empty || owner.HasValue && id == owner.Value.Value))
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

    internal static DocumentModel Map(HouseholdDocument document, MemberId member, bool manager = false)
    {
        var revision = document.Revisions.MaxBy(x => x.Number);
        var canManage = document.IsFamilyDocument ? manager : document.OwnerId == member;
        return new DocumentModel(document.Id.Value, document.Title, document.Provenance,
            document.ExternalUrl is null ? "pdf" : "external", "active", document.UpdatedAtUtc,
            document.Version, revision?.Number, revision?.Length, document.ExternalUrl, canManage,
            canManage ? document.Grants.Select(x => x.MemberId.Value).Order().ToArray() : [], document.AssetId,
            CanRevokeTelegramSearch: !document.IsFamilyDocument && canManage && document.TelegramGroupSearchAllowed,
            IsFamilyDocument: document.IsFamilyDocument, ShareWithWholeFamily: document.ShareWithWholeFamily,
            OwnerId: document.OwnerId.Value);
    }
}
