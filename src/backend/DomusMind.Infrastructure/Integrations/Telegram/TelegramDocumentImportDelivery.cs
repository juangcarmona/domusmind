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

public sealed partial class TelegramDocumentImportDelivery(DomusMindDbContext db, TelegramProcessIdentity process,
    SaveTelegramDocumentImport storage, TelegramDocumentImports imports, TelegramSendPacer pacer,
    ITelegramMessages messages, ITelegramPublicLinks links, ICommandDispatcher commands, TimeProvider time, IConfiguration configuration)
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
        if (row is null)
        {
            await ObservePendingIndexAsync(now, ct);
            return;
        }

        if (row.State is "Pending" or "Saving") await storage.SaveAsync(row, ct);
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

        // Persist the attempt before crossing the network. A claimed receipt can never be sent again.
        if (await UpdateStateAsync(stored.Id, stored.State, "Sending", ct) != 1) return;
        if (!await MaySendAsync(stored, stored.DocumentId, ct))
        {
            await UpdateStateAsync(stored.Id, "Sending", "ReceiptSuppressed", ct);
            return;
        }

        var text = url is null
            ? "El PDF no se guardó en Documentos. Puedes reenviarlo con la indicación de guardado."
            : $"PDF guardado en Documentos. {url}";
        if (url is not null && stored.AllowGroupSearch)
            text += indexState switch
            {
                "ready" => "\nYa puedes preguntar por su contenido en el grupo.",
                "pending" => "\nLa búsqueda de contenido sigue pendiente.",
                "no_text" => "\nEl PDF no contiene texto extraíble. Puedes descargarlo y encontrarlo por título en Documentos.",
                "too_large" => "\nEl texto del PDF supera el límite para la búsqueda de contenido. Puedes descargar el original.",
                "failed" => "\nNo se pudo preparar la búsqueda de contenido. Puedes volver a intentarlo en Documentos.",
                _ => "\nLa búsqueda de contenido no está disponible. Puedes volver a intentarlo en Documentos sin subir el PDF otra vez.",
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
                    var response = await commands.Dispatch(new SetDocumentContentIndexCommand(row.FamilyId, row.UserId,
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
            var index = await db.Set<DocumentContentIndex>().AsNoTracking()
                .SingleOrDefaultAsync(x => x.DocumentId == new DocumentId(documentId) && x.FamilyId == row.FamilyId, ct);
            if (index is { State: "pending", OperationId: not null }) state = "pending";
        }
        catch (Exception) { /* PDF custody is already durable and independent of the index. */ }
        await db.Set<TelegramDocumentImportRecord>().Where(x => x.Id == row.Id && x.IndexState == "pending")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.IndexState, state), ct);
        return state;
    }

    private async Task<bool> MaySendAsync(TelegramDocumentImportRecord intent, Guid? documentId, CancellationToken ct)
    {
        var before = await imports.AuthorityAsync(intent, checkLiveAudience: true, ct);
        if (before is null) return false;
        var after = await imports.AuthorityAsync(intent, checkLiveAudience: false, ct);
        if (after is null || !before.SameRoster(after)) return false;
        if (documentId is not { } id) return true;
        var document = await db.Set<HouseholdDocument>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == new DocumentId(id)
            && x.FamilyId == new FamilyId(intent.FamilyId) && x.OwnerId == new MemberId(intent.PersonId), ct);
        if (document is null) return false;
        return !intent.ShareWithFamily || after.Roster.All(person => person.PersonId == intent.PersonId ||
            document.Grants.Any(grant => grant.MemberId.Value == person.PersonId));
    }

    private Task<int> UpdateStateAsync(Guid id, string previous, string next, CancellationToken ct) =>
        db.Set<TelegramDocumentImportRecord>().Where(x => x.Id == id && x.ProcessOwnerId == process.Id && x.State == previous)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, next), ct);
}
