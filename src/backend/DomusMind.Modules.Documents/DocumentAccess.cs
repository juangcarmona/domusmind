using DomusMind.Modules.Documents.Persistence;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

public sealed class DocumentAccess(DocumentsDbContext db, IFamilyAuthorizationService authorization,
    IAuthUserRepository users, IDocumentStorage storage, IDocumentFamilyMembers familyMembers, DocumentRemovalState removals)
    : IDocumentImportReceiptReader, IDocumentTelegramIndexReader
{
    internal async Task<MemberId> RequireMemberAsync(Guid familyId, Guid userId, CancellationToken ct, bool requirePilot = true)
    {
        if (!await authorization.CanAccessFamilyAsync(userId, familyId, ct))
            throw new DocumentException(403, "document_access_denied");

        var statuses = await users.GetStatusByIdsAsync([userId], ct);
        if (!statuses.TryGetValue(userId, out var status) || status.IsDisabled)
            throw new DocumentException(403, "document_access_denied");

        var member = ReadMembers(familyId).SingleOrDefault(x => x.AuthUserId == userId)
            ?? throw new DocumentException(403, "document_access_denied");
        var memberId = new MemberId(member.Id);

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

    public async Task<DocumentTelegramIndexConsent?> GetConsentAsync(Guid documentId, Guid pairingId,
        long pairingGeneration, CancellationToken ct)
    {
        var consent = await db.Set<HouseholdDocument>().AsNoTracking()
            .Where(document => document.Id == new DocumentId(documentId)
                && document.TelegramPairingId == pairingId
                && document.TelegramPairingGeneration == pairingGeneration
                && document.TelegramGroupSearchAllowed)
            .Select(document => new { document.TelegramShareFileRevisionId, document.IsFamilyDocument })
            .SingleOrDefaultAsync(ct);
        return consent?.TelegramShareFileRevisionId is { } revision
            ? new DocumentTelegramIndexConsent(revision, consent.IsFamilyDocument) : null;
    }

    public async Task<string> GetAdmittedStateAsync(Guid familyId, Guid documentId, Guid pairingId,
        long pairingGeneration, CancellationToken ct)
    {
        var id = new DocumentId(documentId);
        var family = new FamilyId(familyId);
        var state = await (from document in db.Set<HouseholdDocument>().AsNoTracking()
            join index in db.Set<DocumentContentIndex>().AsNoTracking() on document.Id equals index.DocumentId
            where document.Id == id && document.FamilyId == family && index.FamilyId == familyId
                && document.TelegramPairingId == pairingId && document.TelegramPairingGeneration == pairingGeneration
                && document.TelegramGroupSearchAllowed && document.TelegramShareFileRevisionId == index.FileId
                && document.Revisions.OrderByDescending(file => file.Number).Take(1).Any(file => file.Id == index.FileId)
                && index.OperationId != null && (index.State == "pending" || index.State == "failed"
                    || index.State == "ready" && index.ActiveSourceRevision == index.SourceRevision)
            select index.State).SingleOrDefaultAsync(ct);
        return state ?? "unavailable";
    }

    internal IQueryable<HouseholdDocument> Active(Guid familyId)
    {
        removals.RequireOpen();
        var deleted = storage.DeletedDocuments(familyId).Union(removals.Removed).Select(id => new DocumentId(id)).ToArray();
        return db.Set<HouseholdDocument>().Where(x => x.FamilyId == FamilyId.From(familyId)
            && x.DeletedAtUtc == null && !deleted.Contains(x.Id));
    }

    internal IQueryable<HouseholdDocument> Readable(Guid familyId, MemberId memberId)
    {
        var manager = ReadMembers(familyId).Any(member => member.Id == memberId.Value && member.IsAdultManager);
        var query = Active(familyId).AsNoTracking().Where(x => !x.IsFamilyDocument && x.OwnerId == memberId
            || x.IsFamilyDocument && (x.ShareWithWholeFamily || manager)
            || x.Grants.Any(grant => grant.MemberId == memberId));
        foreach (var snapshot in Snapshots(familyId))
        {
            var id = new DocumentId(snapshot.DocumentId);
            var allowed = snapshot.WholeFamily || snapshot.ReaderIds.Contains(memberId.Value);
            query = query.Where(document => document.Id != id || !document.IsFamilyDocument && document.OwnerId == memberId
                || document.IsFamilyDocument && manager
                || allowed && document.Version >= snapshot.MinimumDatabaseVersion);
        }

        // A denial of the removal ledger narrows whatever the restored audience grants, with the same bypass as a snapshot.
        var denied = removals.Denials.DocumentsDeniedTo(memberId.Value).Select(id => new DocumentId(id)).ToArray();
        if (denied.Length > 0)
            query = query.Where(document => !denied.Contains(document.Id) || !document.IsFamilyDocument && document.OwnerId == memberId
                || document.IsFamilyDocument && manager);
        return query;
    }

    /// <summary>
    /// The access snapshots of the private volume, narrowed by the removal ledger: a denied member is not a reader and a revoked
    /// Telegram search is not allowed, whatever an older restored volume says. A snapshot never gains an audience here.
    /// </summary>
    internal IReadOnlyList<DocumentAccessSnapshot> Snapshots(Guid familyId)
    {
        var denials = removals.Denials;
        return storage.AccessSnapshots(familyId).Select(snapshot =>
        {
            var denied = denials.DeniedMembers(snapshot.DocumentId);
            var revoked = denials.IsSearchRevoked(snapshot.DocumentId);
            return denied.Count == 0 && !revoked ? snapshot : snapshot with
            {
                ReaderIds = snapshot.ReaderIds.Where(id => !denied.Contains(id)).ToArray(),
                AllowGroupSearch = snapshot.AllowGroupSearch && !revoked,
            };
        }).ToArray();
    }

    internal IQueryable<HouseholdDocument> ApplyGroupRestrictions(IQueryable<HouseholdDocument> query,
        Guid familyId, MemberId[] roster)
    {
        var members = ReadMembers(familyId).Where(member => roster.Any(id => id.Value == member.Id)).ToArray();
        // A document whose Telegram search was revoked, or that denies a roster member, is out of group search: narrowing only.
        var denials = removals.Denials;
        var excluded = denials.SearchRevoked.Concat(denials.All
            .Where(pair => members.Any(member => pair.Value.Contains(member.Id))).Select(pair => pair.Key))
            .Distinct().Select(id => new DocumentId(id)).ToArray();
        if (excluded.Length > 0) query = query.Where(document => !excluded.Contains(document.Id));
        foreach (var snapshot in Snapshots(familyId))
        {
            var id = new DocumentId(snapshot.DocumentId);
            var covered = members.Where(member => snapshot.ReaderIds.Contains(member.Id)).ToArray();
            var uncovered = members.Where(member => !snapshot.ReaderIds.Contains(member.Id)).ToArray();
            var familyAllowed = members.Count(member => member.IsAdultManager || snapshot.ReaderIds.Contains(member.Id)) == roster.Length;
            var privateAllowed = covered.Length == roster.Length;
            var privateOwner = covered.Length == roster.Length - 1 && uncovered.Length == 1
                ? new MemberId(uncovered[0].Id) : (MemberId?)null;
            query = query.Where(document => document.Id != id || snapshot.AllowGroupSearch
                && document.Version >= snapshot.MinimumDatabaseVersion
                && (snapshot.WholeFamily || document.IsFamilyDocument && familyAllowed
                    || !document.IsFamilyDocument && (privateAllowed || privateOwner == document.OwnerId)));
        }
        return query;
    }

    internal DocumentModel ApplyRecoveryPolicy(Guid familyId, DocumentModel model)
    {
        var snapshot = Snapshots(familyId).SingleOrDefault(item => item.DocumentId == model.Id);
        var denied = removals.Denials.DeniedMembers(model.Id);
        var revoked = removals.Denials.IsSearchRevoked(model.Id);
        if (snapshot is null)
            return denied.Count == 0 && !revoked ? model : model with
            {
                ReaderIds = model.ReaderIds.Where(id => !denied.Contains(id)).ToArray(),
                CanRevokeTelegramSearch = model.CanRevokeTelegramSearch && !revoked,
            };
        var current = model.Version >= snapshot.MinimumDatabaseVersion;
        var readers = !model.CanManage || !current ? []
            : model.ShareWithWholeFamily ? snapshot.ReaderIds
            : model.ReaderIds.Where(snapshot.ReaderIds.Contains).ToArray();
        if (snapshot.WholeFamily && current) readers = model.ReaderIds.Where(id => !denied.Contains(id)).ToArray();
        return model with
        {
            ShareWithWholeFamily = current && model.ShareWithWholeFamily && snapshot.WholeFamily,
            ReaderIds = readers,
            CanRevokeTelegramSearch = model.CanRevokeTelegramSearch && snapshot.AllowGroupSearch,
        };
    }

    internal bool SnapshotAllows(HouseholdDocument document, MemberId member)
    {
        if (removals.Denials.IsDenied(document.Id.Value, member.Value)) return false;
        var snapshot = Snapshots(document.FamilyId.Value).SingleOrDefault(item => item.DocumentId == document.Id.Value);
        return snapshot is null || document.Version >= snapshot.MinimumDatabaseVersion
            && (snapshot.WholeFamily || snapshot.ReaderIds.Contains(member.Value));
    }

    internal IQueryable<HouseholdDocument> Owned(Guid familyId, MemberId memberId) =>
        Active(familyId).Where(x => x.OwnerId == memberId);

    internal IQueryable<HouseholdDocument> Administrable(Guid familyId, MemberId memberId)
    {
        var manager = ReadMembers(familyId).Any(member => member.Id == memberId.Value && member.IsAdultManager);
        return Active(familyId).Where(x => x.IsFamilyDocument ? manager : x.OwnerId == memberId).AsTracking();
    }

    internal Task<bool> IsManagerAsync(Guid familyId, MemberId memberId, CancellationToken ct) =>
        Task.FromResult(ReadMembers(familyId).Any(member => member.Id == memberId.Value && member.IsAdultManager));

    internal async Task<HashSet<MemberId>> ResolveReadersAsync(Guid familyId,
        IReadOnlyList<Guid>? ids, MemberId? owner, CancellationToken ct)
    {
        if (ids is null || ids.Count > 100 || ids.Any(id => id == Guid.Empty || owner.HasValue && id == owner.Value.Value))
            throw new DocumentException(400, "invalid_document_readers");

        var desired = ids.Select(id => new MemberId(id)).ToHashSet();
        var members = ReadMembers(familyId).Where(x => x.AuthUserId != null && desired.Contains(new MemberId(x.Id))).ToArray();
        var statuses = await users.GetStatusByIdsAsync(members.Select(x => x.AuthUserId!.Value).ToArray(), ct);
        if (members.Length != desired.Count || members.Any(x =>
            !statuses.TryGetValue(x.AuthUserId!.Value, out var status) || status.IsDisabled))
            throw new DocumentException(400, "invalid_document_readers");
        return desired;
    }

    internal IReadOnlyList<DocumentFamilyMember> ReadMembers(Guid familyId) =>
        familyMembers.GetMembers(familyId);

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
