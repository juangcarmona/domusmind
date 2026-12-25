namespace DomusMind.Modules.Documents.Contracts;

public sealed record DocumentSynopsisModel(string State, string? Text, string Source, int FileRevision,
    long Version, DateTime? GeneratedAtUtc);

public sealed record UpdateDocumentSynopsisRequest(int FileRevision, long ExpectedDocumentVersion,
    long ExpectedSynopsisVersion, string Text);
