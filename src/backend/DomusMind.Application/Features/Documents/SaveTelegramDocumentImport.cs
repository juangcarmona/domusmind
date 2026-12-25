using DomusMind.Modules.Documents.Contracts;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Family;
using DomusMind.Domain.Documents;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Documents;

public sealed class SaveTelegramDocumentImport(IDomusMindDbContext db, IDocumentStorage storage,
    TelegramDocumentImports imports, ITelegramDocumentImportFence fence, ITelegramDocumentFiles files,
    IngestDocumentPdf ingestion, TimeProvider time)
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
            var saved = await ingestion.RegisterAsync(new RegisterPdfCommand(intent.FamilyId, intent.UserId,
                intent.DocumentRequestId, payload.Title, "Telegram", file.Content, intent.Bytes, FamilyDocument: intent.ShareWithFamily && intent.AllowGroupSearch), limit.Token,
                confirmSource: async (document, revision, token) =>
                {
                    var current = await imports.AuthorityAsync(intent, checkLiveAudience: true, token) ?? throw Denied();
                    if (!before.SameRoster(current)) throw Denied();
                    await fence.LockAsync(intent, current, token);
                    var locked = await imports.AuthorityAsync(intent, checkLiveAudience: false, token);
                    if (locked is null || !current.SameRoster(locked)) throw Denied();
                    var row = await db.Set<TelegramDocumentImportRecord>().SingleOrDefaultAsync(x => x.Id == intent.Id
                        && x.State == "Saving" && x.SaveAttempts == attempt && x.ProcessOwnerId == intent.ProcessOwnerId, token) ?? throw Denied();

                    if (intent.ShareWithFamily)
                    {
                        var readers = locked.Roster.Where(x => x.PersonId != intent.PersonId)
                            .Select(x => new MemberId(x.PersonId)).ToHashSet();
                        document.ShareFromTelegram(intent.PairingId, intent.PairingGeneration, revision,
                            readers, intent.AllowGroupSearch, time.GetUtcNow().UtcDateTime);
                    }

                    row.DocumentId = document.Id.Value;
                    row.State = "Stored";
                    row.Payload = null;
                    row.SaveLeaseUntilUtc = null;
                });
            await MarkStoredAsync(intent, saved.Id, ct);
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
        db.Set<HouseholdDocument>().AsNoTracking().Where(x => x.FamilyId == new FamilyId(intent.FamilyId)
                && x.OwnerId == new MemberId(intent.PersonId) && x.CreationRequestId == intent.DocumentRequestId)
            .Select(x => (Guid?)x.Id.Value).SingleOrDefaultAsync(ct);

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
