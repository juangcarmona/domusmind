using DomusMind.Modules.Documents.Persistence;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

internal static class DocumentReadProjection
{
    internal sealed record Row(DocumentId Id, string Title, string Provenance, string? ExternalUrl,
        DateTime UpdatedAtUtc, long Version, int? Revision, long? Bytes, bool CanManage, Guid? AssetId,
        bool CanRevokeTelegramSearch, bool IsFamilyDocument, bool ShareWithWholeFamily, Guid OwnerId);

    internal static IQueryable<Row> Project(IQueryable<HouseholdDocument> documents, MemberId member, bool manager) =>
        documents.Select(d => new Row(d.Id, d.Title, d.Provenance, d.ExternalUrl, d.UpdatedAtUtc,
            d.Version, d.Revisions.OrderByDescending(x => x.Number).Select(x => (int?)x.Number).FirstOrDefault(),
            d.Revisions.OrderByDescending(x => x.Number).Select(x => (long?)x.Length).FirstOrDefault(),
            d.IsFamilyDocument ? manager : d.OwnerId == member, d.AssetId,
            !d.IsFamilyDocument && d.OwnerId == member && d.TelegramGroupSearchAllowed,
            d.IsFamilyDocument, d.ShareWithWholeFamily, d.OwnerId.Value));

    internal static DocumentModel Map(Row d, IReadOnlyList<Guid> readers) =>
        new(d.Id.Value, d.Title, d.Provenance, d.ExternalUrl is null ? "pdf" : "external", "active", d.UpdatedAtUtc,
            d.Version, d.Revision, d.Bytes, d.ExternalUrl, d.CanManage, readers, d.AssetId,
            CanRevokeTelegramSearch: d.CanRevokeTelegramSearch, IsFamilyDocument: d.IsFamilyDocument,
            ShareWithWholeFamily: d.ShareWithWholeFamily, OwnerId: d.OwnerId);

    internal static async Task<DocumentModel[]> WithSynopses(DocumentsDbContext? db, Guid familyId,
        DocumentModel[] models, CancellationToken ct)
    {
        if (db is null || models.Length == 0) return models;
        var ids = models.Select(m => new DocumentId(m.Id)).ToArray();
        var rows = await db.Set<DocumentSynopsis>().AsNoTracking()
            .Where(s => s.FamilyId == familyId && ids.Contains(s.DocumentId)).ToListAsync(ct);
        return models.Select(model => model with { Synopsis = rows.SingleOrDefault(s => s.DocumentId.Value == model.Id
            && s.FileRevision == model.Revision) is { } row ? DocumentSynopsisMapping.Map(row) : null }).ToArray();
    }
}
