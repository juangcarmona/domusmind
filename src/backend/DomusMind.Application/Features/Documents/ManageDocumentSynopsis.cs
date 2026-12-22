using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Documents;

public sealed record GetDocumentSynopsisQuery(Guid FamilyId, Guid UserId, Guid DocumentId) : IQuery<DocumentSynopsisModel>;
public sealed record UpdateDocumentSynopsisCommand(Guid FamilyId, Guid UserId, Guid DocumentId,
    UpdateDocumentSynopsisRequest Request) : ICommand<DocumentSynopsisModel>;

public sealed class ManageDocumentSynopsis(IDomusMindDbContext db, DocumentAccess access, IDocumentWriteLock writeLock, IDocumentSynopsisGenerator? generator = null)
    : IQueryHandler<GetDocumentSynopsisQuery, DocumentSynopsisModel>,
      ICommandHandler<UpdateDocumentSynopsisCommand, DocumentSynopsisModel>
{
    public async Task<DocumentSynopsisModel> Handle(GetDocumentSynopsisQuery query, CancellationToken ct)
    {
        var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        var document = await access.Readable(query.FamilyId, member).Where(d => d.Id == new DocumentId(query.DocumentId))
            .Select(d => new { File = d.Revisions.OrderByDescending(r => r.Number).Select(r => new { r.Id, r.Number }).FirstOrDefault() })
            .SingleOrDefaultAsync(ct) ?? throw NotFound();
        if (document.File is not { } file) throw new DocumentException(422, "document_index_pdf_required");
        var row = await db.Set<DocumentSynopsis>().AsNoTracking().SingleOrDefaultAsync(s => s.FileId == file.Id
            && s.DocumentId == new DocumentId(query.DocumentId) && s.FamilyId == query.FamilyId, ct);
        if (row is null) return new("unavailable", null, "automatic", file.Number, 0, null);
        var model = Map(row);
        return generator is null && row.Source == "automatic" && row.State is "pending" or "processing" or "unavailable"
            ? model with { State = "unavailable" } : model;
    }

    public async Task<DocumentSynopsisModel> Handle(UpdateDocumentSynopsisCommand command, CancellationToken ct)
    {
        var request = command.Request;
        var text = request.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length > 240 || text.Any(char.IsControl))
            throw new DocumentException(400, "invalid_document_synopsis");
        await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
        await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
        var member = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
        var id = new DocumentId(command.DocumentId);
        var document = await access.Administrable(command.FamilyId, member).Include(d => d.Revisions)
            .SingleOrDefaultAsync(d => d.Id == id, ct) ?? throw NotFound();
        var file = document.Revisions.MaxBy(r => r.Number);
        if (file is null) throw new DocumentException(422, "document_index_pdf_required");
        if (file.Number != request.FileRevision || document.Version != request.ExpectedDocumentVersion)
            throw new DocumentException(409, "document_changed");
        var row = await db.Set<DocumentSynopsis>().SingleOrDefaultAsync(s => s.FileId == file.Id, ct);
        if ((row?.Version ?? 0) != request.ExpectedSynopsisVersion)
            throw new DocumentException(409, "document_synopsis_changed");
        if (row is null)
        {
            row = new() { DocumentId = id, FamilyId = command.FamilyId, FileId = file.Id, FileRevision = file.Number };
            db.Set<DocumentSynopsis>().Add(row);
        }
        row.Text = text;
        row.Source = "manual";
        row.State = "ready";
        row.Version++;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Map(row);
    }

    internal static DocumentSynopsisModel Map(DocumentSynopsis row) =>
        new(row.State, row.Text, row.Source, row.FileRevision, row.Version, row.GeneratedAtUtc);
    private static DocumentException NotFound() => new(404, "document_not_found");
}
