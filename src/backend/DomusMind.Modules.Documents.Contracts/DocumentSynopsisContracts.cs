namespace DomusMind.Modules.Documents.Contracts;

public sealed record DocumentSynopsisInput(string? Text, IReadOnlyList<string> PngPages);
public sealed record GeneratedDocumentSynopsis(string Status, string? Text, string Profile);

public interface IDocumentSynopsisInput
{
    Task<DocumentSynopsisInput> ReadAsync(Stream pdf, CancellationToken cancellationToken);
}

public interface IDocumentSynopsisGenerator
{
    Task<GeneratedDocumentSynopsis?> GenerateAsync(Guid familyId, Guid documentId, Guid fileId,
        DocumentSynopsisInput input, CancellationToken cancellationToken);
}
