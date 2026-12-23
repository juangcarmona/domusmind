using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Documents;

public sealed record GetDocumentsPilotStatusQuery(Guid FamilyId, Guid UserId) : IQuery<DocumentStatusModel>;

public sealed record ListDocumentsQuery(Guid FamilyId, Guid UserId, string? Title, int Offset, Guid? AssetId = null)
    : IQuery<DocumentListModel>;

public sealed record GetDocumentQuery(Guid FamilyId, Guid UserId, Guid DocumentId) : IQuery<DocumentModel>;

public sealed record DownloadDocumentQuery(Guid FamilyId, Guid UserId, Guid DocumentId, int? ExpectedRevision = null)
    : IQuery<DocumentDownload>;

public sealed record DocumentDownload(Stream Content, string Filename);

public sealed class ReadDocument(DocumentAccess access, IDocumentStorage storage, IYakerClient? yaker = null,
    IHerdDocumentAnswersClient? documentAnswers = null, IDomusMindDbContext? db = null)
    : IQueryHandler<GetDocumentsPilotStatusQuery, DocumentStatusModel>,
      IQueryHandler<ListDocumentsQuery, DocumentListModel>,
      IQueryHandler<GetDocumentQuery, DocumentModel>,
      IQueryHandler<DownloadDocumentQuery, DocumentDownload>
{
    private const int PageSize = 50;

    public async Task<DocumentStatusModel> Handle(GetDocumentsPilotStatusQuery query, CancellationToken ct)
    {
        await access.RequireMemberAsync(query.FamilyId, query.UserId, ct, requirePilot: false);
        return new DocumentStatusModel(storage.IsEnabled, storage.IsAvailable, yaker is not null,
            storage.IsEnabled && yaker is not null && documentAnswers?.PersonalQuestionsEnabled == true);
    }

    public async Task<DocumentListModel> Handle(ListDocumentsQuery query, CancellationToken ct)
    {
        var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        var documents = access.Readable(query.FamilyId, member);
        if (query.AssetId is { } asset)
            documents = documents.Where(document => document.AssetId == asset);
        var title = query.Title?.Trim();
        if (title?.Length > 160 || query.Offset < 0)
            throw new DocumentException(400, "invalid_document_search");
        if (!string.IsNullOrEmpty(title))
        {
            var escaped = title.ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            var pattern = "%" + escaped + "%";
            if (db is null) documents = documents.Where(x => EF.Functions.Like(x.Title.ToLower(), pattern, "\\"));
            else documents = documents.Where(x => EF.Functions.Like(x.Title.ToLower(), pattern, "\\") ||
                db.Set<DocumentSynopsis>().Any(s => s.DocumentId == x.Id && s.FamilyId == query.FamilyId
                    && s.FileRevision == x.Revisions.Max(r => r.Number) && s.State == "ready" && s.Text != null
                    && EF.Functions.Like(s.Text.ToLower(), pattern, "\\")));
        }

        var result = await Project(documents.OrderByDescending(x => x.UpdatedAtUtc).ThenBy(x => x.Id)
            .Skip(query.Offset).Take(PageSize), member, await access.IsManagerAsync(query.FamilyId, member, ct)).ToListAsync(ct);
        return new DocumentListModel(await WithSynopses(query.FamilyId, result.Select(x => access.ApplyRecoveryPolicy(query.FamilyId, Map(x, []))).ToArray(), ct));
    }

    public async Task<DocumentModel> Handle(GetDocumentQuery query, CancellationToken ct)
    {
        var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        var document = access.Readable(query.FamilyId, member).Where(x => x.Id == new DocumentId(query.DocumentId));
        var detail = await Project(document, member, await access.IsManagerAsync(query.FamilyId, member, ct)).SingleOrDefaultAsync(ct)
            ?? throw new DocumentException(404, "document_not_found");
        var readers = detail.CanManage
            ? await document.SelectMany(x => x.Grants)
                .Select(x => x.MemberId).ToListAsync(ct)
            : [];
        return (await WithSynopses(query.FamilyId, [access.ApplyRecoveryPolicy(query.FamilyId, Map(detail, readers.Select(x => x.Value).Order().ToList()))], ct))[0];
    }

    public async Task<DocumentDownload> Handle(DownloadDocumentQuery query, CancellationToken ct)
    {
        var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        var id = new DocumentId(query.DocumentId);
        var pdf = await access.Readable(query.FamilyId, member).Where(x => x.Id == id && x.ExternalUrl == null)
            .Select(x => new
            {
                x.Title,
                Revision = x.Revisions.OrderByDescending(r => r.Number)
                    .Select(r => new { r.Id, r.Number, r.Length }).FirstOrDefault(),
            }).SingleOrDefaultAsync(ct);
        if (pdf?.Revision is not { } revision) throw new DocumentException(404, "document_not_found");
        if (query.ExpectedRevision is { } expected && expected != revision.Number)
            throw new DocumentException(409, "document_changed");

        // Authorization, membership and the current revision are resolved for each download.
        var filename = string.Concat(pdf.Title.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_')) + ".pdf";
        var original = storage.OpenPdf(query.FamilyId, revision.Id);
        try
        {
            if (original.Length == revision.Length) return new DocumentDownload(original, filename);
        }
        catch (IOException)
        {
            // The mounted volume can disappear between opening the file and reading its length.
        }
        await original.DisposeAsync();
        throw new DocumentException(503, "document_storage_unavailable");
    }

    private async Task<DocumentModel[]> WithSynopses(Guid familyId, DocumentModel[] models, CancellationToken ct)
    {
        if (db is null || models.Length == 0) return models;
        var ids = models.Select(m => new DocumentId(m.Id)).ToArray();
        var rows = await db.Set<DocumentSynopsis>().AsNoTracking().Where(s => s.FamilyId == familyId && ids.Contains(s.DocumentId)).ToListAsync(ct);
        return models.Select(model => model with { Synopsis = rows.SingleOrDefault(s => s.DocumentId.Value == model.Id
            && s.FileRevision == model.Revision) is { } row ? ManageDocumentSynopsis.Map(row) : null }).ToArray();
    }

    private sealed record DocumentProjection(DocumentId Id, string Title, string Provenance, string? ExternalUrl,
        DateTime UpdatedAtUtc, long Version, int? Revision, long? Bytes, bool CanManage, Guid? AssetId, bool CanRevokeTelegramSearch, bool IsFamilyDocument, bool ShareWithWholeFamily, Guid OwnerId);

    private static IQueryable<DocumentProjection> Project(IQueryable<HouseholdDocument> documents, MemberId member, bool manager) =>
        documents.Select(d => new DocumentProjection(d.Id, d.Title, d.Provenance, d.ExternalUrl, d.UpdatedAtUtc,
            d.Version, d.Revisions.OrderByDescending(x => x.Number).Select(x => (int?)x.Number).FirstOrDefault(),
            d.Revisions.OrderByDescending(x => x.Number).Select(x => (long?)x.Length).FirstOrDefault(),
            d.IsFamilyDocument ? manager : d.OwnerId == member, d.AssetId,
            !d.IsFamilyDocument && d.OwnerId == member && d.TelegramGroupSearchAllowed,
            d.IsFamilyDocument, d.ShareWithWholeFamily, d.OwnerId.Value));

    private static DocumentModel Map(DocumentProjection d, IReadOnlyList<Guid> readers) =>
        new(d.Id.Value, d.Title, d.Provenance, d.ExternalUrl is null ? "pdf" : "external", "active", d.UpdatedAtUtc,
            d.Version, d.Revision, d.Bytes, d.ExternalUrl, d.CanManage, readers, d.AssetId,
            CanRevokeTelegramSearch: d.CanRevokeTelegramSearch, IsFamilyDocument: d.IsFamilyDocument,
            ShareWithWholeFamily: d.ShareWithWholeFamily, OwnerId: d.OwnerId);
}
