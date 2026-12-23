using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramDocumentImportDelivery(DomusMindDbContext db, TelegramProcessIdentity process,
    SaveTelegramDocumentImport storage, TelegramDocumentImports imports, TelegramSendPacer pacer,
    ITelegramMessages messages, ITelegramPublicLinks links, ICommandDispatcher commands, TimeProvider time, IConfiguration configuration, DocumentAccess access, DocumentKnowledgeWork? familyIndexing = null)
{
    public async Task ProcessOneAsync(CancellationToken ct)
    {
        if (!imports.Enabled) return;
        var now = time.GetUtcNow().UtcDateTime;
        var row = await db.Set<TelegramDocumentImportRecord>().AsNoTracking()
            .Where(x => x.ProcessOwnerId == process.Id && x.ExpiresAtUtc > now
                && (x.State == "Pending" || x.State == "Stored" || x.State == "Failed"
                    || x.State == "Saving" && x.SaveLeaseUntilUtc <= now))
            .OrderBy(x => x.CapturedAtUtc).FirstOrDefaultAsync(ct);
        if (row is null) return;

        if (row.State is "Pending" or "Saving")
        {
            try { await storage.SaveAsync(row, ct); }
            finally
            {
                // Apply a live roster change after the document transaction has committed or rolled back.
                await imports.RevokeObservedApprovalAsync(ct);
            }
        }
        db.ChangeTracker.Clear();
        var stored = await db.Set<TelegramDocumentImportRecord>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == row.Id && (x.State == "Stored" || x.State == "Failed"), ct);
        if (stored is null) return;

        var indexState = stored.DocumentId is { } documentId ? await CheckIndexAsync(stored, documentId, ct) : null;
        using var pacing = await pacer.EnterAsync(stored.BotId, stored.ChatId, ct);
        var url = stored.DocumentId is { } savedId ? links.DocumentUrl(savedId) : null;
        if ((stored.State == "Stored" && url is null) || !await MaySendAsync(stored, stored.DocumentId, ct))
        {
            await UpdateStateAsync(stored.Id, stored.State, "ReceiptSuppressed", ct);
            return;
        }

        if (stored.DocumentId is { } indexedId && indexState is ("pending" or "ready"))
        {
            // The import's claim is not a Yaker receipt. Confirm an admitted, current revision
            // before promising progress or search availability in the group.
            var observed = await AdmittedIndexStateAsync(stored, indexedId, ct);
            if (observed != indexState)
            {
                await db.Set<TelegramDocumentImportRecord>().Where(x => x.Id == stored.Id
                    && x.State == "Stored" && x.IndexState == indexState)
                    .ExecuteUpdateAsync(set => set.SetProperty(x => x.IndexState, observed), ct);
                indexState = observed;
            }
        }

        // Persist the attempt before crossing the network. A claimed receipt can never be sent again.
        if (await UpdateStateAsync(stored.Id, stored.State, "Sending", ct) != 1) return;
        if (!await MaySendAsync(stored, stored.DocumentId, ct))
        {
            await UpdateStateAsync(stored.Id, "Sending", "ReceiptSuppressed", ct);
            return;
        }

        var text = url is null
            ? stored.ShareWithFamily
                ? "El PDF no se guardó en Documentos. Puedes volver a adjuntarlo."
                : "El PDF no se guardó en Documentos. Puedes volver a adjuntarlo con la indicación de guardado privado."
            : $"PDF guardado en Documentos. {url}";
        if (url is not null && stored.AllowGroupSearch)
            text += indexState switch
            {
                "ready" => "\nYa puedes preguntar por su contenido en el grupo.",
                "pending" => "\nLa búsqueda de contenido sigue pendiente.",
                "no_text" => "\nEl PDF no contiene texto extraíble. Puedes descargarlo y encontrarlo por título en Documentos.",
                "too_large" => "\nEl texto del PDF supera el límite para la búsqueda de contenido. Puedes descargar el original.",
                "failed" => "\nNo se pudo preparar la búsqueda de contenido. El original sigue disponible en Documentos.",
                _ => stored.ShareWithFamily
                    ? "\nLa búsqueda de contenido no está disponible ahora. Se volverá a intentar automáticamente, sin subir el PDF otra vez."
                    : "\nLa búsqueda de contenido no está disponible. Puedes volver a intentarlo en Documentos sin subir el PDF otra vez.",
            };
        try
        {
            var sent = await messages.SendPlainAsync(stored.ChatId, text, stored.SourceMessageId, ct);
            var outcome = sent.Outcome switch
            {
                "Confirmed" => stored.DocumentId is null ? "FailureNotified" : "Delivered",
                "Rejected" => "ReceiptFailed",
                _ => "ReceiptUncertain",
            };
            await UpdateStateAsync(stored.Id, "Sending", outcome, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception)
        {
            await UpdateStateAsync(stored.Id, "Sending", "ReceiptUncertain", ct);
        }
    }

    private async Task<string?> CheckIndexAsync(TelegramDocumentImportRecord row, Guid documentId, CancellationToken ct)
    {
        if (!row.AllowGroupSearch || row.IndexState is not null) return row.IndexState;
        if (await db.Set<TelegramDocumentImportRecord>().Where(x => x.Id == row.Id && x.State == "Stored"
                && x.IndexState == null)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.IndexState, "pending"), ct) != 1)
            return "pending";

        var state = "unavailable";
        try
        {
            if (configuration.GetValue<bool>("Telegram:DocumentGroupSearchEnabled") && await MaySendAsync(row, documentId, ct))
            {
                var consent = await db.Set<HouseholdDocument>().AsNoTracking()
                    .Where(x => x.Id == new DocumentId(documentId) && x.TelegramPairingId == row.PairingId
                        && x.TelegramPairingGeneration == row.PairingGeneration && x.TelegramGroupSearchAllowed)
                    .Select(x => x.TelegramShareFileRevisionId).SingleOrDefaultAsync(ct);
                if (consent is { } fileRevision)
                {
                    var source = new TelegramDocumentIndexConsent(row.PairingId, row.PairingGeneration, fileRevision);
                    var familyDocument = await db.Set<HouseholdDocument>().AsNoTracking()
                        .AnyAsync(document => document.Id == new DocumentId(documentId) && document.IsFamilyDocument, ct);
                    if (familyDocument && familyIndexing is null) throw new DocumentException(503, "document_index_unavailable");
                    var response = familyDocument
                        ? await familyIndexing!.EnrollAsync(row.FamilyId, new DocumentId(documentId), fileRevision, ct)
                        : await commands.Dispatch(new SetDocumentContentIndexCommand(row.FamilyId, row.UserId,
                            documentId, true, source), ct);
                    state = response.State;
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (DocumentException ex) when (ex.Code == "document_index_no_text")
        {
            state = "no_text";
        }
        catch (DocumentException ex) when (ex.Code == "document_index_text_too_large")
        {
            state = "too_large";
        }
        catch (DocumentException)
        {
            // A lookup can fail after the exact publish operation has been persisted.
            // Keep observing that receipt without submitting the document again.
            state = await AdmittedIndexStateAsync(row, documentId, ct);
        }
        catch (Exception) { /* PDF custody is already durable and independent of the index. */ }
        await db.Set<TelegramDocumentImportRecord>().Where(x => x.Id == row.Id && x.IndexState == "pending")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.IndexState, state), ct);
        return state;
    }

    private async Task<string> AdmittedIndexStateAsync(TelegramDocumentImportRecord row, Guid documentId, CancellationToken ct)
    {
        if (!configuration.GetValue<bool>("Telegram:DocumentGroupSearchEnabled")) return "unavailable";
        var id = new DocumentId(documentId);
        var family = new FamilyId(row.FamilyId);
        var state = await (from document in db.Set<HouseholdDocument>().AsNoTracking()
            join index in db.Set<DocumentContentIndex>().AsNoTracking() on document.Id equals index.DocumentId
            where document.Id == id && document.FamilyId == family && index.FamilyId == row.FamilyId
                && document.TelegramPairingId == row.PairingId && document.TelegramPairingGeneration == row.PairingGeneration
                && document.TelegramGroupSearchAllowed && document.TelegramShareFileRevisionId == index.FileId
                && document.Revisions.OrderByDescending(file => file.Number).Take(1).Any(file => file.Id == index.FileId)
                && index.OperationId != null && (index.State == "pending" || index.State == "failed"
                    || index.State == "ready" && index.ActiveSourceRevision == index.SourceRevision)
            select index.State).SingleOrDefaultAsync(ct);
        return state ?? "unavailable";
    }

    private async Task<bool> MaySendAsync(TelegramDocumentImportRecord intent, Guid? documentId, CancellationToken ct)
    {
        var before = await imports.AuthorityAsync(intent, checkLiveAudience: true, ct);
        await imports.RevokeObservedApprovalAsync(ct);
        if (before is null) return false;
        var after = await imports.AuthorityAsync(intent, checkLiveAudience: false, ct);
        if (after is null || !before.SameRoster(after)) return false;
        if (documentId is not { } id) return true;
        return await access.IsImportReceiptCurrentAsync(intent.FamilyId, id, intent.PersonId,
            after.Roster.Select(person => person.PersonId).ToArray(), intent.ShareWithFamily, ct);
    }

    private Task<int> UpdateStateAsync(Guid id, string previous, string next, CancellationToken ct) =>
        db.Set<TelegramDocumentImportRecord>().Where(x => x.Id == id && x.ProcessOwnerId == process.Id && x.State == previous)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, next), ct);
}
