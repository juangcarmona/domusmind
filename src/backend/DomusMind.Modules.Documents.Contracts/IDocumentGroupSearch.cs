namespace DomusMind.Modules.Documents.Contracts;

/// <summary>The people and pairing a Telegram group question may read documents for.</summary>
public sealed record GroupDocumentSearchScope(Guid FamilyId, Guid PairingId, long PairingGeneration,
    IReadOnlyList<Guid> Roster, bool IncludeFamilyKnowledge = false);

public sealed record GroupDocumentPassage(DocumentContentPassageModel Passage, GroupDocumentEvidence Evidence);

public enum GroupDocumentIndexStatus { NoKnownIssue, NoExtractableText, Partial, Unavailable, Pending }

public sealed record DocumentEvidenceExcerpt(string Id, string Text);

public sealed record DocumentAnswerQuote(string? EvidenceId, string? Text);

/// <summary>A provider answer reduced to the status and the quotes it cites.</summary>
public sealed record DocumentAnswerDraft(string Status, IReadOnlyList<DocumentAnswerQuote?> Quotes);

public sealed record ResolvedDocumentQuestionText(string Text, string? DateLabel = null);

/// <summary>Evidence offered to an answer provider and the check that every quote came from it.</summary>
public interface IDocumentAnswerEvidence
{
    IReadOnlyList<GroupDocumentEvidence> Revisions { get; }

    IReadOnlyList<DocumentEvidenceExcerpt> Excerpts { get; }

    DocumentQuestionModel Resolve(DocumentAnswerDraft? answer);
}

/// <summary>Document search and answer evidence for Telegram group questions, owned by Documents.</summary>
public interface IDocumentGroupSearch
{
    Task<IReadOnlyList<GroupDocumentPassage>> SearchAsync(string query, GroupDocumentSearchScope scope,
        Func<CancellationToken, Task<GroupDocumentSearchScope?>> revalidate, CancellationToken cancellationToken);

    Task<bool> IsEvidenceCurrentAsync(GroupDocumentSearchScope scope, IReadOnlyList<GroupDocumentEvidence> evidence,
        CancellationToken cancellationToken);

    Task<GroupDocumentIndexStatus> GetIndexStatusAsync(GroupDocumentSearchScope scope, CancellationToken cancellationToken);

    /// <summary>Rewrites relative dates with the household civil date; throws a document error when it cannot.</summary>
    Task<ResolvedDocumentQuestionText> ResolveDatesAsync(Guid familyId, string question, string locale,
        DateTimeOffset askedAtUtc, CancellationToken cancellationToken);

    /// <summary>Bounds the passages as provider evidence; throws a document error with status 413 when too large.</summary>
    IDocumentAnswerEvidence PrepareEvidence(IReadOnlyList<GroupDocumentPassage> passages);
}
