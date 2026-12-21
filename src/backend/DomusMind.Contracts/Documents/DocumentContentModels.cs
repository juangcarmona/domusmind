namespace DomusMind.Contracts.Documents;

public sealed record DocumentContentIndexModel(string State, int? FileRevision);

public sealed record DocumentContentPassageModel(Guid DocumentId, string Title, int FileRevision,
    int StartPage, int EndPage, string Text);

public sealed record DocumentContentSearchModel(IReadOnlyList<DocumentContentPassageModel> Passages);
