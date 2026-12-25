using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Documents.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

// The Documents side of the Telegram import: a lookup by creation request, the PDF store and the member's index enrollment.
internal sealed class DocumentTelegramImports(DocumentsDbContext db, IngestDocumentPdf ingestion,
    ManageDocumentContentIndex indexing) : IDocumentTelegramImports, IDocumentTelegramIndexing
{
    public Task<Guid?> FindCreatedAsync(Guid familyId, Guid ownerMemberId, Guid requestId, CancellationToken cancellationToken) =>
        db.Set<HouseholdDocument>().AsNoTracking().Where(x => x.FamilyId == new FamilyId(familyId)
                && x.OwnerId == new MemberId(ownerMemberId) && x.CreationRequestId == requestId)
            .Select(x => (Guid?)x.Id.Value).SingleOrDefaultAsync(cancellationToken);

    public async Task<Guid> RegisterPdfAsync(DocumentTelegramPdf pdf,
        Func<Guid, CancellationToken, Task<DocumentTelegramShare?>> confirm, CancellationToken cancellationToken) =>
        (await ingestion.RegisterAsync(new RegisterDocumentPdf.Command(pdf.FamilyId, pdf.UserId, pdf.RequestId,
            pdf.Title, pdf.Provenance, pdf.Content, pdf.Length, pdf.FamilyDocument), cancellationToken, confirm)).Id;

    public async Task<string> EnrollAsync(Guid familyId, Guid userId, Guid documentId, Guid pairingId,
        long pairingGeneration, Guid fileRevisionId, CancellationToken cancellationToken) =>
        (await indexing.SetAsync(new SetDocumentContentIndex.Command(familyId, userId, documentId, true,
            new TelegramDocumentIndexConsent(pairingId, pairingGeneration, fileRevisionId)), cancellationToken)).State;
}
