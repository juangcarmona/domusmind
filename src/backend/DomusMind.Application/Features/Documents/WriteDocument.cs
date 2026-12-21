using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Domain.HouseholdAssets;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Documents;

public sealed record RegisterPdfCommand(Guid FamilyId, Guid UserId, Guid RequestId,
    string Title, string Provenance, Stream Content, long Length) : ICommand<DocumentModel>;

public sealed record RegisterDocumentReferenceCommand(Guid FamilyId, Guid UserId, Guid RequestId,
    string Title, string Provenance, string Url) : ICommand<DocumentModel>;

public sealed record ReplaceDocumentPdfCommand(Guid FamilyId, Guid UserId, Guid DocumentId, Guid RequestId,
    long ExpectedVersion, Stream Content, long Length) : ICommand<DocumentModel>;

public sealed record SetDocumentReadersCommand(Guid FamilyId, Guid UserId, Guid DocumentId,
    long ExpectedVersion, IReadOnlyList<Guid> MemberIds) : ICommand<DocumentModel>;

public sealed record SetDocumentAssetCommand(Guid FamilyId, Guid UserId, Guid DocumentId,
    long ExpectedVersion, Guid? AssetId) : ICommand<DocumentModel>;

public sealed class WriteDocument(IDomusMindDbContext db, DocumentAccess access, IDocumentWriteLock writeLock,
    IDocumentStorage storage, IEventLogWriter events, TimeProvider time)
    : ICommandHandler<RegisterPdfCommand, DocumentModel>,
      ICommandHandler<RegisterDocumentReferenceCommand, DocumentModel>,
      ICommandHandler<ReplaceDocumentPdfCommand, DocumentModel>,
      ICommandHandler<SetDocumentReadersCommand, DocumentModel>,
      ICommandHandler<SetDocumentAssetCommand, DocumentModel>
{
    public async Task<DocumentModel> Handle(RegisterPdfCommand command, CancellationToken ct)
    {
        var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var title = RequireText(command.Title, 160);
        var provenance = RequireText(command.Provenance, 300);
        RequireRequestId(command.RequestId);
        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        await using var staged = await storage.StagePdfAsync(command.FamilyId, command.Content, command.Length, ct);
        var existing = await FindCreationAsync(command.FamilyId, owner, command.RequestId, ct);
        if (existing is not null)
        {
            RequireSameCreation(existing, title, provenance, null);
            RequireSamePdf(existing.Revisions.Single(x => x.Number == 1), staged);
            return DocumentAccess.Map(existing, owner);
        }

        var now = time.GetUtcNow().UtcDateTime;
        var document = new HouseholdDocument(new FamilyId(command.FamilyId), owner, command.RequestId,
            title, provenance, null, now);
        var revisionId = Guid.NewGuid();
        document.AddPdf(revisionId, command.RequestId, staged.Length, staged.Digest, now);
        db.Set<HouseholdDocument>().Add(document);
        staged.Promote(revisionId);
        return await SaveAsync(document, owner, tx, ct);
    }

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
        var existing = await FindCreationAsync(command.FamilyId, owner, command.RequestId, ct);
        if (existing is not null)
        {
            RequireSameCreation(existing, title, provenance, uri.AbsoluteUri);
            return DocumentAccess.Map(existing, owner);
        }

        var document = new HouseholdDocument(new FamilyId(command.FamilyId), owner, command.RequestId,
            title, provenance, uri, time.GetUtcNow().UtcDateTime);
        db.Set<HouseholdDocument>().Add(document);
        return await SaveAsync(document, owner, tx, ct);
    }

    public async Task<DocumentModel> Handle(ReplaceDocumentPdfCommand command, CancellationToken ct)
    {
        var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        RequireRequestId(command.RequestId);
        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        var document = await GetOwnedAsync(command.FamilyId, owner, command.DocumentId, ct);
        if (document.ExternalUrl is not null) throw new DocumentException(409, "document_is_external");

        var existing = document.Revisions.SingleOrDefault(x => x.RequestId == command.RequestId);
        if (existing is null) RequireVersion(document, command.ExpectedVersion);
        await using var staged = await storage.StagePdfAsync(command.FamilyId, command.Content, command.Length, ct);
        if (existing is not null)
        {
            if (existing.Number == 1) throw new DocumentException(409, "document_request_conflict");
            RequireSamePdf(existing, staged);
            return DocumentAccess.Map(document, owner);
        }

        var revisionId = Guid.NewGuid();
        document.AddPdf(revisionId, command.RequestId, staged.Length, staged.Digest, time.GetUtcNow().UtcDateTime);
        staged.Promote(revisionId);
        return await SaveAsync(document, owner, tx, ct);
    }

    public async Task<DocumentModel> Handle(SetDocumentReadersCommand command, CancellationToken ct)
    {
        var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        var document = await GetOwnedAsync(command.FamilyId, owner, command.DocumentId, ct);
        var readers = await access.ResolveReadersAsync(command.FamilyId, command.MemberIds, owner, ct);
        if (readers.SetEquals(document.Grants.Select(x => x.MemberId))) return DocumentAccess.Map(document, owner);
        RequireVersion(document, command.ExpectedVersion);
        document.SetReaders(readers, time.GetUtcNow().UtcDateTime);
        return await SaveAsync(document, owner, tx, ct);
    }

    public async Task<DocumentModel> Handle(SetDocumentAssetCommand command, CancellationToken ct)
    {
        var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        var document = await GetOwnedAsync(command.FamilyId, owner, command.DocumentId, ct);
        if (document.AssetId == command.AssetId) return DocumentAccess.Map(document, owner);
        RequireVersion(document, command.ExpectedVersion);
        if (command.AssetId is { } assetId)
        {
            var id = AssetId.From(assetId);
            var active = await db.Set<Asset>().AsNoTracking()
                .AnyAsync(asset => asset.Id == id && asset.FamilyId == document.FamilyId && !asset.IsArchived, ct);
            if (!active) throw new DocumentException(404, "document_asset_not_available");
        }
        document.AssociateAsset(command.AssetId, time.GetUtcNow().UtcDateTime);
        return await SaveAsync(document, owner, tx, ct);
    }

    private Task<HouseholdDocument?> FindCreationAsync(Guid familyId, MemberId owner, Guid requestId,
        CancellationToken ct) => access.Owned(familyId, owner)
            .SingleOrDefaultAsync(x => x.CreationRequestId == requestId, ct);

    private async Task<HouseholdDocument> GetOwnedAsync(Guid familyId, MemberId owner, Guid documentId,
        CancellationToken ct) => await access.Owned(familyId, owner)
            .SingleOrDefaultAsync(x => x.Id == new DocumentId(documentId), ct)
        ?? throw new DocumentException(404, "document_not_found");

    private async Task<DocumentModel> SaveAsync(HouseholdDocument document, MemberId owner,
        IDocumentWriteTransaction tx, CancellationToken ct)
    {
        await events.WriteAsync([document], ct);
        await tx.CommitAsync(ct);
        document.ClearDomainEvents();
        return DocumentAccess.Map(document, owner);
    }

    private static void RequireVersion(HouseholdDocument document, long expected)
    {
        if (document.Version != expected) throw new DocumentException(409, "document_changed");
    }

    private static void RequireRequestId(Guid id)
    {
        if (id == Guid.Empty) throw new DocumentException(400, "invalid_document_request");
    }

    private static string RequireText(string? value, int maximum)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > maximum || trimmed.Any(char.IsControl))
            throw new DocumentException(400, "invalid_document_metadata");
        return trimmed;
    }

    private static void RequireSameCreation(HouseholdDocument existing, string title, string provenance, string? url)
    {
        if (existing.Title != title || existing.Provenance != provenance || existing.ExternalUrl != url)
            throw new DocumentException(409, "document_request_conflict");
    }

    private static void RequireSamePdf(DocumentRevision revision, IStagedPdf staged)
    {
        if (revision.Digest != staged.Digest || revision.Length != staged.Length)
            throw new DocumentException(409, "document_request_conflict");
    }
}
