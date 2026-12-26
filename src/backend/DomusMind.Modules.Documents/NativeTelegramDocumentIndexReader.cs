using DomusMind.Domain.Documents;
using DomusMind.Modules.Documents.Contracts;

namespace DomusMind.Modules.Documents;

internal sealed class NativeTelegramDocumentIndexReader(DocumentAccess access, NativeDocumentRetrieval retrieval)
    : IDocumentTelegramIndexReader
{
    public Task<Contracts.DocumentTelegramIndexConsent?> GetConsentAsync(Guid documentId, Guid pairingId,
        long pairingGeneration, CancellationToken ct) => access.GetConsentAsync(documentId, pairingId, pairingGeneration, ct);

    public async Task<string> GetAdmittedStateAsync(Guid familyId, Guid documentId, Guid pairingId,
        long pairingGeneration, CancellationToken ct)
    {
        var id = new DocumentId(documentId);
        var documents = access.Active(familyId).Where(document => document.Id == id && document.TelegramPairingId == pairingId
            && document.TelegramPairingGeneration == pairingGeneration && document.TelegramGroupSearchAllowed
            && document.Revisions.OrderByDescending(file => file.Number).Take(1).Any(file => file.Id == document.TelegramShareFileRevisionId));
        var state = await retrieval.GetStatusAsync(documents, null, ct);
        return state.State == "disabled" ? "unavailable" : state.State;
    }
}
