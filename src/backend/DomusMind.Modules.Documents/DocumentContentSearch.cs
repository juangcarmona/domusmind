using DomusMind.Modules.Documents.Persistence;
using DomusMind.Modules.Documents.Contracts;
using System.Net;
using System.Text;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

internal sealed record DocumentQuestionSearchRequest(Guid FamilyId, Guid UserId, Guid? DocumentId, int? FileRevision);
internal sealed record DocumentQuestionScope(MemberId Member, Guid? DocumentId, int? FileRevision);

internal sealed class DocumentContentSearch(DocumentsDbContext db, DocumentAccess access, IDocumentTextExtractor extractor,
    IDocumentFamilyTimeZoneReader? zones = null, IYakerClient? yaker = null, NativeDocumentRetrieval? native = null) : IDocumentGroupSearch
{
    internal async Task<DocumentContentSearchModel> SearchAsync(SearchDocumentContent.Request query, CancellationToken ct)
    {
        var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        if (native is null && yaker is null) throw Unavailable();

        var search = query.Query?.Trim();
        if (string.IsNullOrEmpty(search) || search.EnumerateRunes().Count() > 2_000)
            throw new DocumentException(400, "invalid_document_content_query");

        var mode = query.Mode switch
        {
            "text" => YakerSearchMode.Text,
            "semantic" => YakerSearchMode.Semantic,
            _ => throw new DocumentException(400, "invalid_document_content_query"),
        };

        var hits = native is null
            ? await SearchScopedAsync(search, mode, Eligible(query.FamilyId, member), Revalidate, ct)
            : await native.SearchAsync(search, query.Mode == "text", access.Readable(query.FamilyId, member),
                async token => await CurrentMember(token) is { } current ? access.Readable(query.FamilyId, current) : null, ct);
        return new(hits.Select(hit => hit.Passage).ToArray());

        async Task<IQueryable<EligibleDocument>?> Revalidate(CancellationToken token) =>
            await CurrentMember(token) is { } current ? Eligible(query.FamilyId, current) : null;

        async Task<MemberId?> CurrentMember(CancellationToken token)
        {
            try
            {
                return await access.RequireMemberAsync(query.FamilyId, query.UserId, token);
            }
            catch (DocumentException error) when (error.Status == 403)
            {
                return null;
            }
        }
    }

    internal async Task<DocumentQuestionScope> ResolveQuestionScopeAsync(DocumentQuestionSearchRequest query, CancellationToken ct)
    {
        if (query.DocumentId is null && query.FileRevision is not null ||
            query.DocumentId is not null && query.FileRevision is not > 0)
            throw new DocumentException(400, "invalid_document_question");

        var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        if (query.DocumentId is { } documentId)
        {
            var id = new DocumentId(documentId);
            var activeRevision = await access.Readable(query.FamilyId, member)
                .Where(document => document.Id == id && document.ExternalUrl == null)
                .SelectMany(document => document.Revisions).MaxAsync(revision => (int?)revision.Number, ct);
            if (activeRevision is null) throw new DocumentException(404, "document_not_found");
            if (activeRevision != query.FileRevision) throw new DocumentException(409, "document_changed");
        }

        return new(member, query.DocumentId, query.FileRevision);
    }

    internal async Task<IReadOnlyList<GroupDocumentPassage>> SearchForQuestionAsync(DocumentQuestionSearchRequest query,
        DocumentQuestionScope scope, string question, CancellationToken ct)
    {
        if (native is not null)
            return await native.SearchAsync(question, false, QuestionDocuments(query.FamilyId, scope), async token =>
            {
                var current = await ResolveQuestionScopeAsync(query, token);
                if (current != scope) throw new DocumentException(409, "document_changed");
                return QuestionDocuments(query.FamilyId, current);
            }, ct);

        if (yaker is null) throw Unavailable();

        return await SearchScopedAsync(question, YakerSearchMode.Semantic, EligibleForQuestion(query.FamilyId, scope),
            async token =>
            {
                var current = await ResolveQuestionScopeAsync(query, token);
                if (current != scope) throw new DocumentException(409, "document_changed");
                return EligibleForQuestion(query.FamilyId, current);
            }, ct, queryEmptyScope: false);
    }

    internal async Task<string> QuestionStatusWithoutEvidenceAsync(
        DocumentQuestionSearchRequest request, DocumentQuestionScope scope, CancellationToken ct)
    {
        if (native is null) return "insufficient_evidence";
        var current = await ResolveQuestionScopeAsync(request, ct);
        if (current != scope) throw new DocumentException(409, "document_changed");
        return await native.GetIndexStatusAsync(QuestionDocuments(request.FamilyId, current), ct) switch
        {
            GroupDocumentIndexStatus.Pending => "reading",
            GroupDocumentIndexStatus.Partial => "partial",
            GroupDocumentIndexStatus.NoExtractableText => "unreadable",
            GroupDocumentIndexStatus.Unavailable => throw Unavailable(),
            _ => "insufficient_evidence",
        };
    }

    internal async Task RequireCurrentQuestionEvidenceAsync(DocumentQuestionSearchRequest query, DocumentQuestionScope scope,
        IReadOnlyList<GroupDocumentEvidence> evidence, CancellationToken ct)
    {
        var current = await ResolveQuestionScopeAsync(query, ct);
        if (current != scope) throw new DocumentException(409, "document_changed");

        if (native is not null)
        {
            if (!await native.IsEvidenceCurrentAsync(QuestionDocuments(query.FamilyId, current), evidence, ct))
                throw new DocumentException(409, "document_changed");
            return;
        }

        var ids = evidence.Select(item => new DocumentId(item.DocumentId)).Distinct().ToArray();
        var active = await EligibleForQuestion(query.FamilyId, current).Where(item => ids.Contains(item.Index.DocumentId))
            .Select(item => new GroupDocumentEvidence(item.Index.DocumentId.Value,
                item.Index.SourceRevision, item.Index.FileRevision)).ToListAsync(ct);
        if (!evidence.All(active.Contains)) throw new DocumentException(409, "document_changed");
    }

    private IQueryable<HouseholdDocument> QuestionDocuments(Guid familyId, DocumentQuestionScope scope)
    {
        var readable = access.Readable(familyId, scope.Member);
        return scope.DocumentId is { } id ? readable.Where(document => document.Id == new DocumentId(id)) : readable;
    }

    private IQueryable<EligibleDocument> EligibleForQuestion(Guid familyId, DocumentQuestionScope scope)
    {
        var eligible = Eligible(familyId, scope.Member);
        if (scope.DocumentId is not { } documentId) return eligible;
        var id = new DocumentId(documentId);
        return eligible.Where(item => item.Index.DocumentId == id && item.Index.FileRevision == scope.FileRevision);
    }

    public async Task<IReadOnlyList<GroupDocumentPassage>> SearchAsync(string query,
        GroupDocumentSearchScope scope, Func<CancellationToken, Task<GroupDocumentSearchScope?>> revalidate,
        CancellationToken ct)
    {
        if (native is not null)
            return await native.SearchAsync(query, false, GroupDocuments(scope), async token =>
            {
                var current = await revalidate(token);
                return current is null ? null : GroupDocuments(current);
            }, ct);

        if (yaker is null) throw Unavailable();
        return await SearchScopedAsync(query, YakerSearchMode.Semantic, Eligible(scope), async token =>
        {
            var current = await revalidate(token);
            return current is null ? null : Eligible(current);
        }, ct, queryEmptyScope: false);
    }

    public async Task<bool> IsEvidenceCurrentAsync(GroupDocumentSearchScope scope,
        IReadOnlyList<GroupDocumentEvidence> evidence, CancellationToken ct)
    {
        if (evidence.Count == 0) return true;
        if (native is not null) return await native.IsEvidenceCurrentAsync(GroupDocuments(scope), evidence, ct);
        var ids = evidence.Select(item => new DocumentId(item.DocumentId)).Distinct().ToArray();
        var current = await Eligible(scope).Where(item => ids.Contains(item.Index.DocumentId))
            .Select(item => new GroupDocumentEvidence(item.Index.DocumentId.Value,
                item.Index.SourceRevision, item.Index.FileRevision)).ToListAsync(ct);
        return evidence.All(current.Contains);
    }

    public async Task<GroupDocumentIndexStatus> GetIndexStatusAsync(GroupDocumentSearchScope scope, CancellationToken ct)
    {
        if (native is not null) return await native.GetIndexStatusAsync(GroupDocuments(scope), ct);

        var files = GroupDocuments(scope).Select(document => new
        {
            document.Id,
            FileId = document.Revisions.OrderByDescending(row => row.Number).Select(row => (Guid?)row.Id).FirstOrDefault(),
        });
        var currentIndexes =
            from file in files
            join index in db.Set<DocumentContentIndex>().AsNoTracking() on file.Id equals index.DocumentId
            where index.FamilyId == scope.FamilyId && file.FileId == index.FileId && index.Profile == extractor.Profile
                && (index.State == "pending" || index.State == "ready" || index.State == "failed")
            select index;
        var statuses =
            (from file in files
             join work in db.Set<DocumentIndexWork>().AsNoTracking() on file.Id equals work.DocumentId
             where work.FamilyId == scope.FamilyId && file.FileId == work.FileId
                 && !currentIndexes.Any(index => index.DocumentId == file.Id && index.FileId == work.FileId)
                 && (work.State == "queued" || work.State == "pending" || work.State == "failed"
                     || work.State == "unavailable" || work.State == "no_text" || work.State == "too_large")
             select work.State == "queued" || work.State == "pending" ? GroupDocumentIndexStatus.Pending
                 : work.State == "no_text" ? GroupDocumentIndexStatus.NoExtractableText : GroupDocumentIndexStatus.Unavailable)
            .Concat(currentIndexes.Where(index => index.State != "ready").Select(index => index.State == "pending"
                ? GroupDocumentIndexStatus.Pending : GroupDocumentIndexStatus.Unavailable));
        return await statuses.OrderByDescending(value => value).FirstOrDefaultAsync(ct);
    }

    public async Task<ResolvedDocumentQuestionText> ResolveDatesAsync(Guid familyId, string question, string locale,
        DateTimeOffset askedAtUtc, CancellationToken ct)
    {
        var resolved = await DocumentQuestionDates.ResolveAsync(zones, familyId, question, locale, askedAtUtc, ct);
        return new(resolved.Text, resolved.DateLabel);
    }

    public IDocumentAnswerEvidence PrepareEvidence(IReadOnlyList<GroupDocumentPassage> passages) =>
        new DocumentAnswerEvidence(passages);

    private async Task<IReadOnlyList<GroupDocumentPassage>> SearchScopedAsync(string search, YakerSearchMode mode,
        IQueryable<EligibleDocument> initial, Func<CancellationToken, Task<IQueryable<EligibleDocument>?>> revalidate,
        CancellationToken ct, bool queryEmptyScope = true)
    {
        // Fetch at most one pair past the transport budget so the reader can reject the full
        // scope without clipping it. Yaker enforces active revisions again before retrieval.
        var enrolled = await initial.Select(row => new { row.Index.DocumentId, row.Index.SourceRevision })
            .OrderBy(row => row.DocumentId).Take(257).ToListAsync(ct);
        if (!queryEmptyScope && enrolled.Count == 0) return [];
        var allowed = enrolled.ToDictionary(row => new YakerSourceRevision(
            DocumentContentIndex.SourceKey(row.DocumentId), row.SourceRevision), row => row.DocumentId);

        IReadOnlyList<YakerPassage> hits;
        try
        {
            hits = await yaker!.SearchRestrictedAsync(search, mode, 5, allowed.Keys.ToArray(), ct);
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
        if (requestedHits.Length == 0) return [];
        var eligibleAfterSearch = await revalidate(ct);
        if (eligibleAfterSearch is null) return [];

        var hitDocuments = requestedHits.Select(hit => allowed[new(hit.SourceKey, hit.Revision)]).Distinct().ToArray();
        var current = await eligibleAfterSearch.Where(row => hitDocuments.Contains(row.Index.DocumentId)).ToListAsync(ct);
        var indices = current.ToDictionary(row => new YakerSourceRevision(
            DocumentContentIndex.SourceKey(row.Index.DocumentId), row.Index.SourceRevision));
        var cited = new List<GroupDocumentPassage>();
        foreach (var hit in requestedHits)
        {
            if (!indices.TryGetValue(new(hit.SourceKey, hit.Revision), out var eligible) ||
                string.IsNullOrWhiteSpace(hit.Text) || hit.StartLine < 1 || hit.EndLine < hit.StartLine ||
                hit.EndLine > eligible.Index.LinePages.Length)
                continue;

            var pages = eligible.Index.LinePages.AsSpan(hit.StartLine - 1, hit.EndLine - hit.StartLine + 1);
            if (pages.ContainsAnyExceptInRange(1, int.MaxValue)) continue;
            var passage = new DocumentContentPassageModel(eligible.Index.DocumentId.Value, eligible.Title,
                eligible.Index.FileRevision, pages[0], pages[^1], hit.Text);
            cited.Add(new(passage, new(passage.DocumentId, eligible.Index.SourceRevision, passage.FileRevision)));
        }
        return cited;
    }

    private IQueryable<EligibleDocument> Eligible(Guid familyId, MemberId member) =>
        from document in access.Readable(familyId, member)
        join index in db.Set<DocumentContentIndex>().AsNoTracking() on document.Id equals index.DocumentId
        where index.FamilyId == familyId && index.State == "ready" && index.Profile == extractor.Profile &&
              index.SourceRevision == index.ActiveSourceRevision && document.ExternalUrl == null &&
              document.Revisions.OrderByDescending(x => x.Number).Select(x => (Guid?)x.Id).FirstOrDefault() == index.FileId
        select new EligibleDocument { Index = index, Title = document.Title };

    private IQueryable<EligibleDocument> Eligible(GroupDocumentSearchScope scope) =>
        from document in GroupDocuments(scope)
        join index in db.Set<DocumentContentIndex>().AsNoTracking() on document.Id equals index.DocumentId
        where index.FamilyId == scope.FamilyId && index.State == "ready" && index.Profile == extractor.Profile
            && index.SourceRevision == index.ActiveSourceRevision
            && document.Revisions.OrderByDescending(row => row.Number).Select(row => (Guid?)row.Id).FirstOrDefault() == index.FileId
        select new EligibleDocument { Index = index, Title = document.Title };

    private IQueryable<HouseholdDocument> GroupDocuments(GroupDocumentSearchScope scope)
    {
        var roster = scope.Roster.Select(id => new MemberId(id)).ToArray();
        var family = FamilyId.From(scope.FamilyId);
        var known = access.ReadMembers(scope.FamilyId).Where(member => roster.Any(id => id.Value == member.Id)).ToArray();
        var fullRosterKnown = known.Length == roster.Length;
        var membersNeedingGrants = known.Where(member => !member.IsAdultManager)
            .Select(member => new MemberId(member.Id)).ToArray();
        return from document in access.ApplyGroupRestrictions(access.Active(scope.FamilyId).AsNoTracking(), scope.FamilyId, roster)
               where document.FamilyId == family
                    && (document.IsFamilyDocument
                        ? scope.IncludeFamilyKnowledge && (document.ShareWithWholeFamily || fullRosterKnown
                            && document.Grants.Count(grant => membersNeedingGrants.Contains(grant.MemberId)) == membersNeedingGrants.Length)
                        : document.TelegramPairingId == scope.PairingId && document.TelegramPairingGeneration == scope.PairingGeneration
                            && document.TelegramGroupSearchAllowed && document.TelegramShareFileRevisionId != null
                            && document.TelegramShareFileRevisionId == document.Revisions.OrderByDescending(row => row.Number)
                                .Select(row => (Guid?)row.Id).FirstOrDefault()
                            && roster.Contains(document.OwnerId)
                            && document.Grants.Count(grant => roster.Contains(grant.MemberId)) == roster.Length - 1)
                    && document.ExternalUrl == null
               select document;
    }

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
