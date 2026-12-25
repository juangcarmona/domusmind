namespace DomusMind.Modules.Documents.Contracts;

public sealed record DocumentTelegramImportItem(Guid? DocumentId, string State, string? IndexState,
    DateTime CapturedAtUtc);

public interface IDocumentTelegramImportActivity
{
    bool Enabled { get; }
    Task<string?> GetVerifiedBotUsernameAsync(Guid familyId, CancellationToken cancellationToken);
    Task<IReadOnlyList<DocumentTelegramImportItem>> GetRecentAsync(Guid familyId, Guid userId,
        Guid personId, CancellationToken cancellationToken);
}
