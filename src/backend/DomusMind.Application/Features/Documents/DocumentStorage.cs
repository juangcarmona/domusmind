namespace DomusMind.Application.Features.Documents;

public static class DocumentPilotLimits
{
    public const int PdfBytes = 10 * 1024 * 1024;
    public const int HouseholdBytes = 100 * 1024 * 1024;
    public const int RequestBytes = PdfBytes + 64 * 1024;
}

public interface IDocumentStorage
{
    bool IsEnabled { get; }
    bool IsAvailable { get; }
    Task<IStagedPdf> StagePdfAsync(Guid familyId, Stream content, long length, CancellationToken ct);
    Stream OpenPdf(Guid familyId, Guid revisionId);
}

public interface IStagedPdf : IAsyncDisposable
{
    long Length { get; }
    string Digest { get; }
    void Promote(Guid revisionId);
}

public interface IDocumentWriteLock
{
    Task<IDocumentWriteTransaction> BeginAsync(Guid familyId, CancellationToken ct);
}

public interface IDocumentWriteTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}

public sealed class DocumentException(int status, string code) : Exception("The document operation could not be completed.")
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}
