using DomusMind.Modules.Documents.Contracts;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class SaveTelegramDocumentImport(IDomusMindDbContext db, IDocumentStorage storage,
    TelegramDocumentImports imports, ITelegramDocumentImportFence fence, ITelegramDocumentFiles files,
    IDocumentTelegramImports documents, TimeProvider time)
{
    public async Task SaveAsync(TelegramDocumentImportRecord intent, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var lease = now.AddSeconds(75);
        var attempt = intent.SaveAttempts + 1;
        if (await db.Set<TelegramDocumentImportRecord>().Where(x => x.Id == intent.Id && x.ExpiresAtUtc > now
                && x.SaveAttempts == intent.SaveAttempts
                && (x.State == "Pending" || x.State == "Saving" && x.SaveLeaseUntilUtc <= now))
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, "Saving")
                .SetProperty(x => x.SaveLeaseUntilUtc, lease).SetProperty(x => x.SaveAttempts, attempt), ct) != 1) return;

        if (await FindCommittedAsync(intent, ct) is { } existingId)
        {
            await MarkStoredAsync(intent, existingId, ct);
            return;
        }

        if (attempt > 2 || imports.Read(intent) is not { } payload)
        {
            await FailAsync(intent, "Failed", ct);
            return;
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            if (!storage.IsAvailable) throw new DocumentException(503, "document_storage_unavailable");
            var before = await imports.AuthorityAsync(intent, checkLiveAudience: true, limit.Token) ?? throw Denied();
            await using var file = await files.OpenAsync(intent.BotId, payload.FileId, intent.Bytes, limit.Token);
            var savedId = await documents.RegisterPdfAsync(new DocumentTelegramPdf(intent.FamilyId, intent.UserId,
                intent.DocumentRequestId, payload.Title, "Telegram", file.Content, intent.Bytes,
                FamilyDocument: intent.ShareWithFamily && intent.AllowGroupSearch), async (documentId, token) =>
                {
                    var current = await imports.AuthorityAsync(intent, checkLiveAudience: true, token) ?? throw Denied();
                    if (!before.SameRoster(current)) throw Denied();
                    await fence.LockAsync(intent, current, token);
                    var locked = await imports.AuthorityAsync(intent, checkLiveAudience: false, token);
                    if (locked is null || !current.SameRoster(locked)) throw Denied();
                    var row = await db.Set<TelegramDocumentImportRecord>().SingleOrDefaultAsync(x => x.Id == intent.Id
                        && x.State == "Saving" && x.SaveAttempts == attempt && x.ProcessOwnerId == intent.ProcessOwnerId, token) ?? throw Denied();

                    var share = intent.ShareWithFamily
                        ? new DocumentTelegramShare(intent.PairingId, intent.PairingGeneration,
                            locked.Roster.Where(x => x.PersonId != intent.PersonId).Select(x => x.PersonId).ToArray(),
                            intent.AllowGroupSearch)
                        : null;
                    row.DocumentId = documentId;
                    row.State = "Stored";
                    row.Payload = null;
                    row.SaveLeaseUntilUtc = null;
                    return share;
                }, limit.Token);
            await MarkStoredAsync(intent, savedId, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (DocumentException ex) when (ex.Status < 500)
        {
            await FailAsync(intent, ex.Status == 403 ? "Denied" : "Failed", ct);
        }
        catch (Exception ex) when (ex is TelegramTransportUnavailableException or DocumentException
            or OperationCanceledException or DbUpdateException or IOException)
        {
            // The result of a PostgreSQL commit can be unknown. A fresh scope must check the
            // exact creation request before it retries or closes the stored import.
        }
    }

    private Task<Guid?> FindCommittedAsync(TelegramDocumentImportRecord intent, CancellationToken ct) =>
        documents.FindCreatedAsync(intent.FamilyId, intent.PersonId, intent.DocumentRequestId, ct);

    private async Task MarkStoredAsync(TelegramDocumentImportRecord intent, Guid documentId, CancellationToken ct)
    {
        await db.Set<TelegramDocumentImportRecord>().Where(x => x.Id == intent.Id && x.State == "Saving")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, "Stored").SetProperty(x => x.DocumentId, documentId)
                .SetProperty(x => x.Payload, (byte[]?)null).SetProperty(x => x.SaveLeaseUntilUtc, (DateTime?)null), ct);
        imports.Forget(intent);
    }

    private async Task FailAsync(TelegramDocumentImportRecord intent, string state, CancellationToken ct)
    {
        await db.Set<TelegramDocumentImportRecord>().Where(x => x.Id == intent.Id && x.State == "Saving")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, state)
                .SetProperty(x => x.Payload, (byte[]?)null).SetProperty(x => x.SaveLeaseUntilUtc, (DateTime?)null), ct);
        imports.Forget(intent);
    }

    private static DocumentException Denied() => new(403, "document_import_denied");
}
