using DomusMind.Modules.Documents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Application.Features.Documents.DocumentWriteInputs;

namespace DomusMind.Application.Features.Documents;

public sealed record RegisterPdfCommand(Guid FamilyId, Guid UserId, Guid RequestId,
    string Title, string Provenance, Stream Content, long Length, bool FamilyDocument = false) : ICommand<DocumentModel>;

public sealed record RegisterDocumentReferenceCommand(Guid FamilyId, Guid UserId, Guid RequestId,
    string Title, string Provenance, string Url, bool FamilyDocument = false) : ICommand<DocumentModel>;

public sealed record ReplaceDocumentPdfCommand(Guid FamilyId, Guid UserId, Guid DocumentId, Guid RequestId,
    long ExpectedVersion, Stream Content, long Length) : ICommand<DocumentModel>;

public sealed record SetDocumentReadersCommand(Guid FamilyId, Guid UserId, Guid DocumentId,
    long ExpectedVersion, IReadOnlyList<Guid> MemberIds, bool ShareWithWholeFamily = false) : ICommand<DocumentModel>;

public sealed record SetDocumentAssetCommand(Guid FamilyId, Guid UserId, Guid DocumentId,
    long ExpectedVersion, Guid? AssetId) : ICommand<DocumentModel>;

public sealed record RevokeDocumentTelegramSearchCommand(Guid FamilyId, Guid UserId, Guid DocumentId)
    : ICommand<DocumentModel>;

public sealed class WriteDocument(IDomusMindDbContext db, DocumentAccess access, IDocumentWriteLock writeLock,
    IDocumentStorage storage, IEventLogWriter events, TimeProvider time, IngestDocumentPdf pdf,
    IDocumentAssetAvailability? assets = null)
    : ICommandHandler<RegisterPdfCommand, DocumentModel>,
      ICommandHandler<RegisterDocumentReferenceCommand, DocumentModel>,
      ICommandHandler<ReplaceDocumentPdfCommand, DocumentModel>,
      ICommandHandler<SetDocumentReadersCommand, DocumentModel>,
      ICommandHandler<SetDocumentAssetCommand, DocumentModel>,
      ICommandHandler<RevokeDocumentTelegramSearchCommand, DocumentModel>
{
    public Task<DocumentModel> Handle(RegisterPdfCommand command, CancellationToken ct) =>
        pdf.RegisterAsync(command, ct);

    public async Task<DocumentModel> Handle(RegisterDocumentReferenceCommand command, CancellationToken ct)
    {
        var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var title = RequireText(command.Title, 160);
        var provenance = RequireText(command.Provenance, 300);
        RequireRequestId(command.RequestId);
        var url = RequireText(command.Url, 2048);
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
            || uri.UserInfo.Length != 0 || uri.AbsoluteUri.Length > 2048)
            throw new DocumentException(400, "invalid_document_url");

        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
        await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var existing = await FindCreationAsync(command.FamilyId, owner, command.RequestId, ct);
        if (existing is not null)
        {
            RequireSameCreation(existing, title, provenance, uri.AbsoluteUri);
            return DocumentAccess.Map(existing, owner, await access.IsManagerAsync(command.FamilyId, owner, ct));
        }

        var document = new HouseholdDocument(new FamilyId(command.FamilyId), owner, command.RequestId,
            title, provenance, uri, time.GetUtcNow().UtcDateTime, command.FamilyDocument);
        db.Set<HouseholdDocument>().Add(document);
        return await SaveAsync(document, owner, tx, ct);
    }

    public async Task<DocumentModel> Handle(ReplaceDocumentPdfCommand command, CancellationToken ct)
    {
        var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        RequireRequestId(command.RequestId);
        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
        await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var document = await GetManagedAsync(command.FamilyId, owner, command.DocumentId, ct);
        if (document.ExternalUrl is not null) throw new DocumentException(409, "document_is_external");

        var existing = document.Revisions.SingleOrDefault(x => x.RequestId == command.RequestId);
        if (existing is null) RequireVersion(document, command.ExpectedVersion);
        await using var staged = await storage.StagePdfAsync(command.FamilyId, command.Content, command.Length, ct);
        if (existing is not null)
        {
            if (existing.Number == 1) throw new DocumentException(409, "document_request_conflict");
            RequireSamePdf(existing, staged);
            return DocumentAccess.Map(document, owner, await access.IsManagerAsync(command.FamilyId, owner, ct));
        }

        var revisionId = Guid.NewGuid();
        document.AddPdf(revisionId, command.RequestId, staged.Length, staged.Digest, time.GetUtcNow().UtcDateTime);
        db.Set<DocumentSynopsis>().Add(new() { DocumentId = document.Id, FamilyId = command.FamilyId, FileId = revisionId, FileRevision = document.Revisions.Count });
        staged.Promote(revisionId);
        if (document.IsFamilyDocument) await QueueIndexAsync(document, revisionId, ct);
        return (await SaveAsync(document, owner, tx, ct)) with { SearchState = document.IsFamilyDocument ? "pending" : null };
    }

    public async Task<DocumentModel> Handle(SetDocumentReadersCommand command, CancellationToken ct)
    {
        var actor = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
        await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var document = await GetManagedAsync(command.FamilyId, actor, command.DocumentId, ct);
        var readers = await access.ResolveReadersAsync(command.FamilyId, command.MemberIds, document.IsFamilyDocument ? null : document.OwnerId, ct);
        if (command.ShareWithWholeFamily && !document.IsFamilyDocument)
            throw new DocumentException(409, "document_private_scope");
        var unchanged = command.ShareWithWholeFamily == document.ShareWithWholeFamily
            && (command.ShareWithWholeFamily || readers.SetEquals(document.Grants.Select(x => x.MemberId)));
        var previous = storage.AccessSnapshots(command.FamilyId).SingleOrDefault(item => item.DocumentId == command.DocumentId);
        var expansion = command.ShareWithWholeFamily
            ? !document.ShareWithWholeFamily || previous is { WholeFamily: false }
            : readers.Any(member => !access.SnapshotAllows(document, member)
                || !document.ShareWithWholeFamily && !document.Grants.Any(grant => grant.MemberId == member));
        if (!unchanged) RequireVersion(document, command.ExpectedVersion);
        if (!command.ShareWithWholeFamily)
        {
            var safeReaders = readers.Where(member => access.SnapshotAllows(document, member)
                && (document.ShareWithWholeFamily || document.Grants.Any(grant => grant.MemberId == member)))
                .Select(member => member.Value).ToArray();
            // Negative authority is durable first. A failed/uncommitted positive change cannot overwrite it.
            storage.RecordAccessSnapshot(new(command.FamilyId, command.DocumentId, document.Version, 0,
                false, safeReaders, (previous?.AllowGroupSearch ?? true) && (document.IsFamilyDocument || document.TelegramGroupSearchAllowed)));
        }
        if (command.ShareWithWholeFamily) document.ShareWithFamily(time.GetUtcNow().UtcDateTime);
        else document.SetReaders(readers, time.GetUtcNow().UtcDateTime);
        var result = await SaveAsync(document, actor, tx, ct);
        storage.RecordAccessSnapshot(new(command.FamilyId, command.DocumentId, document.Version,
            expansion ? document.Version : 0, document.ShareWithWholeFamily,
            document.Grants.Select(grant => grant.MemberId.Value).ToArray(),
            (previous?.AllowGroupSearch ?? true) && (document.IsFamilyDocument || document.TelegramGroupSearchAllowed)));
        return result;
    }

    public async Task<DocumentModel> Handle(SetDocumentAssetCommand command, CancellationToken ct)
    {
        var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
        await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var document = await GetManagedAsync(command.FamilyId, owner, command.DocumentId, ct);
        if (document.AssetId == command.AssetId) return DocumentAccess.Map(document, owner, await access.IsManagerAsync(command.FamilyId, owner, ct));
        RequireVersion(document, command.ExpectedVersion);
        if (command.AssetId is { } assetId)
        {
            var active = await (assets ?? new DomusMind.Application.Features.HouseholdAssets.DocumentAssetAvailability(db))
                .IsActiveAsync(document.FamilyId.Value, assetId, ct);
            if (!active) throw new DocumentException(404, "document_asset_not_available");
        }
        document.AssociateAsset(command.AssetId, time.GetUtcNow().UtcDateTime);
        return await SaveAsync(document, owner, tx, ct);
    }

    public async Task<DocumentModel> Handle(RevokeDocumentTelegramSearchCommand command, CancellationToken ct)
    {
        var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
        await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var document = await GetManagedAsync(command.FamilyId, owner, command.DocumentId, ct);
        storage.RecordAccessSnapshot(new(command.FamilyId, command.DocumentId, document.Version, 0,
            document.ShareWithWholeFamily, document.Grants.Select(grant => grant.MemberId.Value).ToArray(), false));
        if (!document.TelegramGroupSearchAllowed) return DocumentAccess.Map(document, owner, await access.IsManagerAsync(command.FamilyId, owner, ct));
        document.RevokeTelegramGroupSearch(time.GetUtcNow().UtcDateTime);
        return await SaveAsync(document, owner, tx, ct);
    }

    private async Task<HouseholdDocument?> FindCreationAsync(Guid familyId, MemberId owner, Guid requestId,
        CancellationToken ct)
    {
        var document = await db.Set<HouseholdDocument>().SingleOrDefaultAsync(x => x.FamilyId == new FamilyId(familyId)
            && x.OwnerId == owner && x.CreationRequestId == requestId, ct);
        if (document is not null && (document.DeletedAtUtc is not null || storage.DeletedDocuments(familyId).Contains(document.Id.Value)))
            throw new DocumentException(410, "document_deleted");
        return document;
    }

    private async Task<HouseholdDocument> GetManagedAsync(Guid familyId, MemberId owner, Guid documentId,
        CancellationToken ct) {
        return await access.Administrable(familyId, owner)
            .SingleOrDefaultAsync(x => x.Id == new DocumentId(documentId), ct)
        ?? throw new DocumentException(404, "document_not_found");
    }

    private async Task QueueIndexAsync(HouseholdDocument document, Guid fileId, CancellationToken ct)
    {
        var work = await db.Set<DocumentIndexWork>().SingleOrDefaultAsync(x => x.DocumentId == document.Id, ct);
        if (work is null) db.Set<DocumentIndexWork>().Add(new DocumentIndexWork
            { DocumentId = document.Id, FamilyId = document.FamilyId.Value, FileId = fileId });
        else { work.FileId = fileId; work.NextAttemptAtUtc = default; work.State = "queued"; work.ErrorCode = null; }
    }

    private async Task<DocumentModel> SaveAsync(HouseholdDocument document, MemberId owner,
        IDocumentWriteTransaction tx, CancellationToken ct)
    {
        await events.WriteAsync([document], ct);
        await tx.CommitAsync(ct);
        document.ClearDomainEvents();
        return DocumentAccess.Map(document, owner, await access.IsManagerAsync(document.FamilyId.Value, owner, ct));
    }

    private static void RequireVersion(HouseholdDocument document, long expected)
    {
        if (document.Version != expected) throw new DocumentException(409, "document_changed");
    }

}
