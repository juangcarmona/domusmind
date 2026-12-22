namespace DomusMind.Contracts.Documents;

public sealed record DocumentContentIndexModel(string State, int? FileRevision, bool Retryable = false);

public sealed record DocumentContentPassageModel(Guid DocumentId, string Title, int FileRevision,
    int StartPage, int EndPage, string Text);

public sealed record DocumentContentSearchModel(IReadOnlyList<DocumentContentPassageModel> Passages);

public sealed record DocumentQuestionRequest(string Question, string? Locale, Guid? DocumentId, int? FileRevision);

public sealed record DocumentQuestionModel(string Status, IReadOnlyList<DocumentContentPassageModel> Quotes);
