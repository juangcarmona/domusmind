namespace DomusMind.Modules.Documents.Contracts;

public sealed record DocumentTelegramIndexConsent(Guid FileRevisionId, bool IsFamilyDocument);

public interface IDocumentTelegramIndexReader
{
    Task<DocumentTelegramIndexConsent?> GetConsentAsync(Guid documentId, Guid pairingId,
        long pairingGeneration, CancellationToken cancellationToken);

    Task<string> GetAdmittedStateAsync(Guid familyId, Guid documentId, Guid pairingId,
        long pairingGeneration, CancellationToken cancellationToken);
}
