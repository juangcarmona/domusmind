using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Documents;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Documents;

public sealed record GetTelegramDocumentImportsQuery(Guid FamilyId, Guid UserId)
    : IQuery<TelegramDocumentImportsModel>;

public sealed class GetTelegramDocumentImports(IDomusMindDbContext db, DocumentAccess documents,
    TelegramDocumentImports imports) : IQueryHandler<GetTelegramDocumentImportsQuery, TelegramDocumentImportsModel>
{
    public async Task<TelegramDocumentImportsModel> Handle(GetTelegramDocumentImportsQuery query, CancellationToken ct)
    {
        var member = await documents.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        if (!imports.Enabled) return new(false, null, []);
        var botUsername = await db.Set<TelegramPairingRecord>().AsNoTracking()
            .Where(x => x.FamilyId == query.FamilyId && x.State == "Verified")
            .Select(x => x.BotUsername).SingleOrDefaultAsync(ct);
        var activity = await db.Set<TelegramDocumentImportRecord>().AsNoTracking().Where(x => x.FamilyId == query.FamilyId
                && x.UserId == query.UserId && x.PersonId == member.Value)
            .OrderByDescending(x => x.CapturedAtUtc).Take(20)
            .Select(x => new TelegramDocumentImportModel(x.DocumentId, x.State, x.IndexState, x.CapturedAtUtc))
            .ToListAsync(ct);
        return new(true, botUsername, activity);
    }
}
