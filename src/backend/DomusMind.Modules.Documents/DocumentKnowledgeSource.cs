using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Documents.Persistence;
using DomusMind.Modules.Knowledge.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

// BR-SEARCH-ONLY-WITHIN-SCOPE. The caller is an auth user; Documents owns member resolution and revision visibility.
internal sealed class DocumentKnowledgeSource(DocumentsDbContext db, DocumentAccess access, IDocumentStorage storage,
    IUserFamilyAccessReader families) : IPermittedVersionSource, IDocumentContentSource, ISourceVersions, IIndexableVersionSource
{
    public string OwningModule => DocumentRemovalState.SourceKind;

    public async Task<IReadOnlyList<PermittedVersion>> PermittedVersionsAsync(
        KnowledgeCaller caller, CancellationToken cancellationToken)
    {
        if (!storage.IsEnabled || !storage.IsAvailable ||
            await families.GetFamilyIdForUserAsync(caller.UserId, cancellationToken) is not { } family)
            return [];

        var member = await access.RequireMemberAsync(family, caller.UserId, cancellationToken);
        var files = await Eligible(access.Readable(family, member)).ToListAsync(cancellationToken);
        return files.Select(VersionOf).ToArray();
    }

    public async Task<IReadOnlyList<PermittedVersion>> IndexableVersionsAsync(CancellationToken cancellationToken)
    {
        if (!storage.IsEnabled || !storage.IsAvailable) return [];

        var familyIds = await db.Set<HouseholdDocument>().AsNoTracking()
            .Where(document => document.DeletedAtUtc == null && document.ExternalUrl == null)
            .Select(document => document.FamilyId).Distinct().ToListAsync(cancellationToken);
        var versions = new List<PermittedVersion>();
        foreach (var family in familyIds)
        {
            var files = await Eligible(access.Active(family.Value).AsNoTracking()).ToListAsync(cancellationToken);
            versions.AddRange(files.Select(VersionOf));
        }

        return versions;
    }

    public async Task<Stream?> OpenAsync(string sourceId, string version, CancellationToken cancellationToken)
    {
        if (!Guid.TryParseExact(version, "D", out var revision))
            return null;

        var file = await CurrentAsync(sourceId, cancellationToken);
        return file is not null && file.FileId == revision ? storage.OpenPdf(file.FamilyId.Value, revision) : null;
    }

    public async Task<string?> CurrentVersionAsync(string recordId, CancellationToken cancellationToken)
    {
        var file = await CurrentAsync(recordId, cancellationToken);
        return file?.FileId.ToString("D");
    }

    private async Task<IndexedDocument?> CurrentAsync(string sourceId, CancellationToken ct)
    {
        if (!storage.IsEnabled || !storage.IsAvailable || !Guid.TryParseExact(sourceId, "D", out var id))
            return null;

        var documentId = new DocumentId(id);
        var family = await db.Set<HouseholdDocument>().AsNoTracking()
            .Where(document => document.Id == documentId)
            .Select(document => (FamilyId?)document.FamilyId).SingleOrDefaultAsync(ct);
        return family is { } familyId
            ? await Eligible(access.Active(familyId.Value).AsNoTracking().Where(document => document.Id == documentId))
                .SingleOrDefaultAsync(ct)
            : null;
    }

    // Only the current revision of a document admitted for indexing is eligible. A withdrawal wins over an older queue entry.
    internal IQueryable<IndexedDocument> Eligible(IQueryable<HouseholdDocument> documents) =>
        from document in documents
        from file in document.Revisions.OrderByDescending(file => file.Number).Take(1)
        where document.ExternalUrl == null
            && (db.Set<DocumentIndexWork>().Any(work => work.DocumentId == document.Id && work.FileId == file.Id)
                ? db.Set<DocumentIndexWork>().Any(work => work.DocumentId == document.Id && work.FileId == file.Id
                    && (work.State == "native-queued" || work.State == "telegram-queued"
                        && document.TelegramGroupSearchAllowed && document.TelegramShareFileRevisionId == file.Id
                        || work.State != "cancelled" && work.State != "telegram-queued" && !db.Set<DocumentContentIndex>()
                            .Any(index => index.DocumentId == document.Id && index.FileId == file.Id
                                && (index.State == "disabled" || index.State == "withdrawing"
                                    || index.RequiresTelegramSearchConsent && (!document.TelegramGroupSearchAllowed
                                        || document.TelegramShareFileRevisionId != file.Id)))))
                : db.Set<DocumentContentIndex>().Any(index => index.DocumentId == document.Id && index.FileId == file.Id
                    && index.State != "disabled" && index.State != "withdrawing"
                    && (!index.RequiresTelegramSearchConsent || document.TelegramGroupSearchAllowed
                        && document.TelegramShareFileRevisionId == file.Id)))
        select new IndexedDocument(document.Id, document.FamilyId, file.Id, file.Number, document.Title);

    internal PermittedVersion VersionOf(IndexedDocument file) =>
        new(OwningModule, file.Id.Value.ToString("D"), file.FileId.ToString("D"));

    internal sealed record IndexedDocument(DocumentId Id, FamilyId FamilyId, Guid FileId, int Number, string Title);
}
