using System.Net;
using System.Text;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Documents;

public sealed record SearchDocumentContentQuery(Guid FamilyId, Guid UserId, string Query, string Mode)
    : IQuery<DocumentContentSearchModel>;

public sealed class SearchDocumentContent(IDomusMindDbContext db, DocumentAccess access, IDocumentTextExtractor extractor,
    IYakerClient? yaker = null) : IQueryHandler<SearchDocumentContentQuery, DocumentContentSearchModel>
{
    public async Task<DocumentContentSearchModel> Handle(SearchDocumentContentQuery query, CancellationToken ct)
    {
        var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        if (yaker is null) throw Unavailable();

        var search = query.Query?.Trim();
        if (string.IsNullOrEmpty(search) || search.EnumerateRunes().Count() > 2_000)
            throw new DocumentException(400, "invalid_document_content_query");

        var mode = query.Mode switch
        {
            "text" => YakerSearchMode.Text,
            "semantic" => YakerSearchMode.Semantic,
            _ => throw new DocumentException(400, "invalid_document_content_query"),
        };

        // Fetch at most one pair past the transport budget so the reader can reject the full
        // scope without clipping it. Yaker enforces active revisions again before retrieval.
        var enrolled = await Eligible(query.FamilyId, member).Select(row => new { row.Index.DocumentId, row.Index.SourceRevision })
            .OrderBy(row => row.DocumentId).Take(257).ToListAsync(ct);
        var allowed = enrolled.ToDictionary(row => new YakerSourceRevision(
            DocumentContentIndex.SourceKey(row.DocumentId), row.SourceRevision), row => row.DocumentId);

        IReadOnlyList<YakerPassage> hits;
        try
        {
            hits = await yaker.SearchRestrictedAsync(search, mode, 5, allowed.Keys.ToArray(), ct);
        }
        catch (YakerRequestException ex) when (ex.Code == "source_too_large" &&
            ex.StatusCode == HttpStatusCode.RequestEntityTooLarge)
        {
            throw new DocumentException(413, "source_too_large");
        }
        catch (YakerRequestException ex) when (ex.Code == "invalid_source_scope" &&
            ex.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            throw new DocumentException(422, "invalid_source_scope");
        }
        catch (Exception ex) when (IsUnavailable(ex, ct))
        {
            throw Unavailable();
        }

        var requestedHits = hits.Where(hit => hit is not null &&
            allowed.ContainsKey(new(hit.SourceKey, hit.Revision))).ToArray();
        if (requestedHits.Length == 0) return new([]);

        try
        {
            member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        }
        catch (DocumentException ex) when (ex.Status == 403)
        {
            return new([]);
        }

        var hitDocuments = requestedHits.Select(hit => allowed[new(hit.SourceKey, hit.Revision)]).Distinct().ToArray();
        var current = await Eligible(query.FamilyId, member).Where(row => hitDocuments.Contains(row.Index.DocumentId))
            .ToListAsync(ct);
        var indices = current.ToDictionary(row => new YakerSourceRevision(
            DocumentContentIndex.SourceKey(row.Index.DocumentId), row.Index.SourceRevision));
        var cited = new List<DocumentContentPassageModel>();
        foreach (var hit in requestedHits)
        {
            if (!indices.TryGetValue(new(hit.SourceKey, hit.Revision), out var eligible) ||
                string.IsNullOrWhiteSpace(hit.Text) || hit.StartLine < 1 || hit.EndLine < hit.StartLine ||
                hit.EndLine > eligible.Index.LinePages.Length)
                continue;

            var pages = eligible.Index.LinePages.AsSpan(hit.StartLine - 1, hit.EndLine - hit.StartLine + 1);
            if (pages.ContainsAnyExceptInRange(1, int.MaxValue)) continue;
            cited.Add(new(eligible.Index.DocumentId.Value, eligible.Title, eligible.Index.FileRevision,
                pages[0], pages[^1], hit.Text));
        }
        return new(cited);
    }

    private IQueryable<EligibleDocument> Eligible(Guid familyId, MemberId member) =>
        from document in access.Readable(familyId, member)
        join index in db.Set<DocumentContentIndex>().AsNoTracking() on document.Id equals index.DocumentId
        where index.FamilyId == familyId && index.State == "ready" && index.Profile == extractor.Profile &&
              index.SourceRevision == index.ActiveSourceRevision && document.ExternalUrl == null &&
              document.Revisions.OrderByDescending(x => x.Number).Select(x => (Guid?)x.Id).FirstOrDefault() == index.FileId
        select new EligibleDocument { Index = index, Title = document.Title };

    private sealed class EligibleDocument
    {
        public required DocumentContentIndex Index { get; init; }
        public required string Title { get; init; }
    }

    internal static bool IsUnavailable(Exception exception, CancellationToken ct) =>
        exception is HttpRequestException or JsonException or InvalidDataException or IOException ||
        exception is OperationCanceledException && !ct.IsCancellationRequested;

    internal static DocumentException Unavailable() => new(503, "document_index_unavailable");
}
