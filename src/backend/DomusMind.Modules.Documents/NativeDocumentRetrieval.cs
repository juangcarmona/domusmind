using System.Globalization;
using DomusMind.Domain.Documents;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Knowledge.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

// The incoming query is already scoped by Documents to the member or the verified group.
internal sealed class NativeDocumentRetrieval(DocumentKnowledgeSource source, IKnowledgeDocumentSearch knowledge)
{
    internal async Task<IReadOnlyList<GroupDocumentPassage>> SearchAsync(string query, bool textOnly,
        IQueryable<HouseholdDocument> initial, Func<CancellationToken, Task<IQueryable<HouseholdDocument>?>> revalidate,
        CancellationToken ct)
    {
        var approved = await BoundedScopeAsync(initial, ct);
        if (approved.Count == 0) return [];

        var answer = await knowledge.SearchAsync(approved.Select(source.VersionOf).ToArray(), query, textOnly, 5, ct);
        if (!answer.ReadsOpen || !answer.MeaningAvailable) throw DocumentContentSearch.Unavailable();
        if (answer.Passages.Count == 0 || await revalidate(ct) is not { } current) return [];

        var files = (await BoundedScopeAsync(current, ct)).ToDictionary(source.VersionOf);
        var cited = new List<GroupDocumentPassage>();
        foreach (var hit in answer.Passages)
        {
            if (!files.TryGetValue(new(hit.OwningModule, hit.SourceId, hit.Version), out var file)
                || !hit.Place.StartsWith("page ", StringComparison.Ordinal)
                || !int.TryParse(hit.Place.AsSpan(5), NumberStyles.None, CultureInfo.InvariantCulture, out var page)
                || page < 1 || string.IsNullOrWhiteSpace(hit.Text))
                continue;

            var passage = new DocumentContentPassageModel(file.Id.Value, file.Title, file.Number, page, page, hit.Text);
            cited.Add(new GroupDocumentPassage(passage, new(file.Id.Value, hit.Version, file.Number)));
        }

        return cited;
    }

    internal async Task<bool> IsEvidenceCurrentAsync(IQueryable<HouseholdDocument> documents,
        IReadOnlyList<GroupDocumentEvidence> evidence, CancellationToken ct)
    {
        var current = (await BoundedScopeAsync(documents, ct))
            .Select(file => new GroupDocumentEvidence(file.Id.Value, source.VersionOf(file).Version, file.Number)).ToHashSet();
        return evidence.All(current.Contains);
    }

    internal async Task<DocumentContentIndexModel> GetStatusAsync(IQueryable<HouseholdDocument> documents,
        int? revision, CancellationToken ct)
    {
        var file = await source.Eligible(documents).SingleOrDefaultAsync(ct);
        if (file is null) return new("disabled", revision);
        var version = source.VersionOf(file);
        var statuses = await knowledge.GetReadinessAsync([version], ct);
        var status = statuses[version];
        return new(status.Readiness switch
        {
            NativeDocumentReadiness.Ready => "ready",
            NativeDocumentReadiness.Reading => "reading",
            NativeDocumentReadiness.Partial => "partial",
            NativeDocumentReadiness.Unreadable => "unreadable",
            NativeDocumentReadiness.TooLarge => "too_large",
            NativeDocumentReadiness.Failed => "failed",
            NativeDocumentReadiness.NoExtractableText => "no_text",
            NativeDocumentReadiness.Unavailable => "unavailable",
            _ => "pending",
        }, file.Number, status.Retryable, status.MissingPages);
    }

    internal async Task<GroupDocumentIndexStatus> GetIndexStatusAsync(IQueryable<HouseholdDocument> documents, CancellationToken ct)
    {
        var approved = await BoundedScopeAsync(documents, ct);
        if (approved.Count == 0) return default;
        var statuses = await knowledge.GetReadinessAsync(approved.Select(source.VersionOf).ToArray(), ct);
        return statuses.Values.Select(status => status.Readiness switch
        {
            NativeDocumentReadiness.Pending or NativeDocumentReadiness.Reading => GroupDocumentIndexStatus.Pending,
            NativeDocumentReadiness.Failed or NativeDocumentReadiness.Unavailable => GroupDocumentIndexStatus.Unavailable,
            NativeDocumentReadiness.NoExtractableText or NativeDocumentReadiness.Unreadable or NativeDocumentReadiness.TooLarge => GroupDocumentIndexStatus.NoExtractableText,
            NativeDocumentReadiness.Partial => GroupDocumentIndexStatus.Partial,
            _ => GroupDocumentIndexStatus.NoKnownIssue,
        }).Max();
    }

    private async Task<List<DocumentKnowledgeSource.IndexedDocument>> BoundedScopeAsync(
        IQueryable<HouseholdDocument> documents, CancellationToken ct)
    {
        var files = await source.Eligible(documents).Take(257).ToListAsync(ct);
        if (files.Count > 256) throw new DocumentException(422, "invalid_source_scope");
        return files;
    }
}
