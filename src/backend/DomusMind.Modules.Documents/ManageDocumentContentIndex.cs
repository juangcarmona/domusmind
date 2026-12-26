using DomusMind.Modules.Documents.Persistence;
using DomusMind.Modules.Documents.Contracts;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

internal sealed record TelegramDocumentIndexConsent(Guid PairingId, long PairingGeneration, Guid FileRevisionId);

// The content-index machinery behind the use cases, the family enrollment work and the Telegram indexing port.
internal sealed class ManageDocumentContentIndex(DocumentsDbContext db, DocumentAccess access, IDocumentStorage storage,
    IDocumentTextExtractor extractor, IDocumentIndexWriteLock serialization, IYakerClient? yaker = null, NativeDocumentRetrieval? native = null)
{
    public async Task<DocumentContentIndexModel> GetAsync(GetDocumentContentIndex.Query query, CancellationToken ct)
    {
        var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        var documentId = new DocumentId(query.DocumentId);
        var pdf = await SelectFile(access.Readable(query.FamilyId, member), documentId).SingleOrDefaultAsync(ct)
            ?? throw NotFound();

        if (native is not null)
            return await native.GetStatusAsync(access.Readable(query.FamilyId, member).Where(x => x.Id == documentId), pdf.Number, ct);

        var index = await db.Set<DocumentContentIndex>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.DocumentId == documentId && x.FamilyId == query.FamilyId, ct);
        if (yaker is null) return new("unavailable", index?.FileRevision);
        if (index is null)
        {
            var work = await db.Set<DocumentIndexWork>().AsNoTracking().SingleOrDefaultAsync(x =>
                x.DocumentId == documentId && x.FileId == pdf.Id, ct);
            return work is null ? new("disabled", pdf.Number) : new(work.State == "queued" ? "pending" : work.State, pdf.Number);
        }
        if (index.State == "withdrawing") return new("unavailable", index.FileRevision);
        if (index.State != "disabled" && (index.FileId != pdf.Id || index.Profile != extractor.Profile))
            return new("stale", pdf.Number);
        return new(index.State, index.FileRevision);
    }

    public async Task<DocumentContentIndexModel> SetAsync(SetDocumentContentIndex.Command command, CancellationToken ct)
    {
        var documentId = new DocumentId(command.DocumentId);
        // Authorize before acquiring a cross-process lock, then check again from the database.
        var member = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct, requirePilot: command.Enabled);
        if (!await access.Administrable(command.FamilyId, member).AnyAsync(x => x.Id == documentId, ct))
            throw NotFound();

        await using var mutation = await serialization.AcquireAsync(command.DocumentId, ct);
        member = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct, requirePilot: command.Enabled);
        var pdf = await CurrentOwnedFile(command.FamilyId, documentId, member, ct);
        RequireTelegramConsent(command.TelegramConsent, pdf);
        if (pdf.Id is not { } fileId || pdf.Number is not { } number)
            throw new DocumentException(422, "document_index_pdf_required");

        if (native is not null)
        {
            await SetNativeAdmissionAsync(command, documentId, fileId, ct);
            return command.Enabled
                ? await native.GetStatusAsync(access.Administrable(command.FamilyId, member).Where(x => x.Id == documentId), number, ct)
                : new("disabled", number);
        }

        var index = await db.Set<DocumentContentIndex>()
            .SingleOrDefaultAsync(x => x.DocumentId == documentId && x.FamilyId == command.FamilyId, ct);
        try
        {
            if (!command.Enabled)
            {
                if (index is not null) await WithdrawAsync(index, ct);
                await db.Set<DocumentIndexWork>().Where(work => work.DocumentId == documentId)
                    .ExecuteUpdateAsync(set => set.SetProperty(work => work.State, "cancelled"), ct);
                return new("disabled", number);
            }

            await db.Set<DocumentIndexWork>().Where(work => work.DocumentId == documentId && work.FileId == fileId)
                .ExecuteUpdateAsync(set => set.SetProperty(work => work.State, "queued")
                    .SetProperty(work => work.NextAttemptAtUtc, DateTime.MinValue).SetProperty(work => work.ErrorCode, (string?)null), ct);
            return await EnrollAsync(command, documentId, index, fileId, number, ct);
        }
        catch (YakerRequestException ex) when (ex.Code == "source_too_large" &&
            ex.StatusCode == HttpStatusCode.RequestEntityTooLarge)
        {
            throw new DocumentException(413, "document_index_text_too_large");
        }
        catch (Exception ex) when (DocumentContentSearch.IsUnavailable(ex, ct))
        {
            throw DocumentContentSearch.Unavailable();
        }
    }

    public async Task<DocumentContentIndexModel> RefreshAsync(RefreshDocumentContentIndex.Command command, CancellationToken ct)
    {
        if (native is null && yaker is null) throw DocumentContentSearch.Unavailable();
        var id = new DocumentId(command.DocumentId);
        var member = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        if (!await access.Administrable(command.FamilyId, member).AnyAsync(x => x.Id == id, ct)) throw NotFound();

        await using var mutation = await serialization.AcquireAsync(command.DocumentId, ct);
        member = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var pdf = await CurrentOwnedFile(command.FamilyId, id, member, ct);
        if (pdf.Number != command.FileRevision) return new("stale", pdf.Number);
        if (native is not null)
            return await native.GetStatusAsync(access.Administrable(command.FamilyId, member).Where(x => x.Id == id), pdf.Number, ct);
        var index = await db.Set<DocumentContentIndex>()
            .SingleOrDefaultAsync(x => x.DocumentId == id && x.FamilyId == command.FamilyId, ct);
        if (index is null) return new("disabled", pdf.Number);
        if (index.State == "withdrawing") return new("unavailable", pdf.Number);
        if (index.State == "disabled") return new("disabled", pdf.Number);
        if (index.FileId != pdf.Id || index.Profile != extractor.Profile) return new("stale", pdf.Number);
        if (index is not { State: "pending", OperationId: { } operationId }) return new(index.State, pdf.Number);
        try
        {
            var operation = await yaker!.GetOperationAsync(operationId, ct);
            if ((await CurrentOwnedFile(command.FamilyId, id, member, ct)).Id != pdf.Id)
                return new("stale", pdf.Number);
            return await ObserveAsync(index, operation, ct);
        }
        catch (Exception ex) when (DocumentContentSearch.IsUnavailable(ex, ct))
        {
            throw DocumentContentSearch.Unavailable();
        }
    }

    private async Task SetNativeAdmissionAsync(SetDocumentContentIndex.Command command, DocumentId documentId,
        Guid fileId, CancellationToken ct)
    {
        var work = await db.Set<DocumentIndexWork>().SingleOrDefaultAsync(x => x.DocumentId == documentId, ct);
        if (work is null)
        {
            work = new DocumentIndexWork { DocumentId = documentId, FamilyId = command.FamilyId };
            db.Set<DocumentIndexWork>().Add(work);
        }
        work.FileId = fileId;
        work.State = !command.Enabled ? "cancelled"
            : command.TelegramConsent is not null ? "telegram-queued" : "native-queued";
        work.NextAttemptAtUtc = default;
        work.ErrorCode = null;
        await db.SaveChangesAsync(ct);
    }

    internal async Task<DocumentContentIndexModel> EnrollFamilyAsync(Guid familyId, DocumentId id, Guid expectedFile, CancellationToken ct)
    {
        await using var mutation = await serialization.AcquireAsync(id.Value, ct);
        async Task<FileProjection> Current(CancellationToken token)
        {
            if (await db.Set<DocumentIndexWork>().AsNoTracking().AnyAsync(work => work.DocumentId == id
                && work.FileId == expectedFile && work.State == "cancelled", token))
                throw new DocumentException(409, "document_index_disabled");
            return await SelectFile(access.Active(familyId).Where(document => document.IsFamilyDocument).AsNoTracking(), id)
                .SingleOrDefaultAsync(token) ?? throw NotFound();
        }
        var file = await Current(ct);
        if (file.Id != expectedFile || file.Number is not { } number)
            throw new DocumentException(409, "document_revision_changed");
        if (native is not null)
            return await native.GetStatusAsync(access.Active(familyId).Where(document => document.Id == id), number, ct);
        var index = await db.Set<DocumentContentIndex>().SingleOrDefaultAsync(x => x.DocumentId == id && x.FamilyId == familyId, ct);
        return await EnrollAsync(new SetDocumentContentIndex.Command(familyId, Guid.Empty, id.Value, true), id, index, expectedFile, number, ct, Current);
    }

    internal async Task RetireDeletedEvidenceAsync(DocumentDeletion deletion, CancellationToken ct)
    {
        if (yaker is null) throw DocumentContentSearch.Unavailable();
        var id = new DocumentId(deletion.DocumentId);
        await using var mutation = await serialization.AcquireAsync(id.Value, ct);
        var index = await db.Set<DocumentContentIndex>().SingleOrDefaultAsync(item => item.DocumentId == id, ct);
        if (index is not null)
        {
            index.BeginWithdrawal();
            await db.SaveChangesAsync(ct);
        }
        // Unlike disabling an index, deletion permanently retires the source, including unknown future revisions.
        var receipt = await yaker.RetireSourceAsync(DocumentContentIndex.SourceKey(id), ct);
        if (!receipt.Confirmed) throw new DocumentException(503, "document_index_withdrawal_unconfirmed");
        if (index is not null)
        {
            index.FinishWithdrawal();
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task<DocumentContentIndexModel> EnrollAsync(SetDocumentContentIndex.Command command,
        DocumentId documentId, DocumentContentIndex? index, Guid fileId, int fileRevision, CancellationToken ct,
        Func<CancellationToken, Task<FileProjection>>? resolveCurrent = null)
    {
        if (yaker is null) throw DocumentContentSearch.Unavailable();
        var sameFile = index?.FileId == fileId && index.Profile == extractor.Profile;
        if (sameFile && index is { State: "ready" }) return new("ready", fileRevision);

        // The restricted route checks the reader's assertion grant AND the collection mode.
        // Confirm this before sending any text, including when a legacy uniform Yaker is configured.
        var check = await yaker.SearchRestrictedAsync("document index readiness", YakerSearchMode.Text, 1, [], ct);
        if (check.Count != 0) throw DocumentContentSearch.Unavailable();

        if (index is { State: "withdrawing" } || index is { State: "pending" } && !sameFile)
            await WithdrawAsync(index, ct);

        var sourceKey = DocumentContentIndex.SourceKey(documentId);
        if (index is { State: "pending" or "failed", OperationId: { } operationId } && sameFile)
        {
            var known = await yaker.GetOperationAsync(operationId, ct);
            if (known.Id != operationId || !index.Matches(known)) throw DocumentContentSearch.Unavailable();
            if (known.State != "failed" || known.Failure?.Retryable != true)
            {
                if (command.TelegramConsent is null) index.AllowWebObservation();
                return await ObserveAsync(index, known, ct);
            }
            // A failed revision may never have been active. Confirm its durable exact fence before
            // allocating a fresh immutable revision; ordinary active-revision withdrawal is insufficient.
            // An unsupported receipt leaves the failed operation retryable with the same identity.
            await ObserveAsync(index, known, ct);
            if (!await yaker.RetireExactRevisionAsync(sourceKey, index.SourceRevision, ct))
                throw new DocumentException(503, "document_index_withdrawal_unconfirmed");
            await WithdrawAsync(index, ct);
        }

        using var pdf = storage.OpenPdf(command.FamilyId, fileId);
        var extracted = extractor.Extract(pdf, ct);
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(extracted.Text)));
        FileProjection current;
        if (resolveCurrent is not null) current = await resolveCurrent(ct);
        else
        {
            var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct, requirePilot: command.Enabled);
            current = await CurrentOwnedFile(command.FamilyId, documentId, owner, ct);
        }
        if (current.Id != fileId) throw new DocumentException(409, "document_revision_changed");
        RequireTelegramConsent(command.TelegramConsent, current);

        if (index is null)
        {
            index = new DocumentContentIndex(documentId, command.FamilyId);
            db.Set<DocumentContentIndex>().Add(index);
        }

        if (!sameFile || index.State == "disabled")
        {
            index.Enroll(fileId, fileRevision, extractor.Profile, digest, extracted.LinePages, command.TelegramConsent is not null);
            await db.SaveChangesAsync(ct);
        }
        else if (index.TextDigest != digest || !index.LinePages.SequenceEqual(extracted.LinePages))
        {
            // A re-extraction may only reuse a revision when its profile, text and map match.
            throw new DocumentException(409, "document_index_extraction_changed");
        }

        var operation = await yaker.PublishAsync(sourceKey,
            new(index.SourceRevision, "text/plain", extracted.Text, null, index.ActiveSourceRevision), ct);
        if (resolveCurrent is not null && (await resolveCurrent(ct)).Id != fileId)
            throw new DocumentException(409, "document_revision_changed");
        if (command.TelegramConsent is null) index.AllowWebObservation();
        var result = await ObserveAsync(index, operation, ct);
        for (var poll = 0; poll < 6 && result.State == "pending"; poll++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(250), ct);
            operation = await yaker.GetOperationAsync(operation.Id, ct);
            result = await ObserveAsync(index, operation, ct);
        }
        return result;
    }

    private async Task<DocumentContentIndexModel> ObserveAsync(DocumentContentIndex index, YakerOperation operation,
        CancellationToken ct)
    {
        if (!index.Matches(operation)) throw DocumentContentSearch.Unavailable();

        index.Observe(operation.Id, operation.State);
        await db.SaveChangesAsync(ct);
        return new(index.State, index.FileRevision, operation.Failure?.Retryable == true);
    }

    private async Task WithdrawAsync(DocumentContentIndex index, CancellationToken ct)
    {
        if (index.State == "disabled") return;
        var unknownAdmission = index.OperationId is null && index.State is ("pending" or "withdrawing");
        index.BeginWithdrawal();
        await db.SaveChangesAsync(ct);
        if (yaker is null) throw DocumentContentSearch.Unavailable();

        var source = DocumentContentIndex.SourceKey(index.DocumentId);
        var current = index.SourceRevision;
        if (index.ActiveSourceRevision is { } knownActive && knownActive != current)
        {
            try
            {
                await yaker.WithdrawAsync(source, knownActive, ct);
            }
            catch (YakerRequestException ex) when (ex.StatusCode == HttpStatusCode.Conflict && ex.Code == "revision_mismatch")
            {
                // A pending replacement can become active before the withdrawal reaches Yaker.
                // Reconcile only the two exact revisions known to DomusMind.
            }
        }

        if (unknownAdmission)
        {
            // Earlier servers also return 204 for an unknown source. Keep excluding this
            // revision until Yaker explicitly confirms that even a late PUT is fenced.
            if (!await yaker.RetireExactRevisionAsync(source, current, ct))
                throw new DocumentException(503, "document_index_withdrawal_unconfirmed");
        }
        else
        {
            await yaker.WithdrawAsync(source, current, ct);
        }
        index.FinishWithdrawal();
        await db.SaveChangesAsync(ct);
    }

    private async Task<FileProjection> CurrentOwnedFile(Guid familyId, DocumentId id, MemberId owner, CancellationToken ct) =>
        await SelectFile(access.Administrable(familyId, owner).AsNoTracking(), id).SingleOrDefaultAsync(ct) ?? throw NotFound();

    private static IQueryable<FileProjection> SelectFile(IQueryable<HouseholdDocument> documents, DocumentId id) =>
        documents.Where(x => x.Id == id).Select(document => new FileProjection(
            document.Revisions.OrderByDescending(x => x.Number).Select(x => (Guid?)x.Id).FirstOrDefault(),
            document.Revisions.OrderByDescending(x => x.Number).Select(x => (int?)x.Number).FirstOrDefault(),
            document.TelegramPairingId, document.TelegramPairingGeneration, document.TelegramShareFileRevisionId,
            document.TelegramGroupSearchAllowed));

    private static void RequireTelegramConsent(TelegramDocumentIndexConsent? consent, FileProjection file)
    {
        if (consent is { } source && (file.Id != source.FileRevisionId || file.PairingId != source.PairingId
            || file.PairingGeneration != source.PairingGeneration || file.ShareRevision != source.FileRevisionId
            || !file.GroupSearchAllowed))
            throw new DocumentException(403, "document_telegram_search_consent_revoked");
    }

    private sealed record FileProjection(Guid? Id, int? Number, Guid? PairingId, long? PairingGeneration,
        Guid? ShareRevision, bool GroupSearchAllowed);

    private static DocumentException NotFound() => new(404, "document_not_found");
}
