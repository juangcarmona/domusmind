using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class DocumentTelegramImportActivity(IDomusMindDbContext db, TelegramDocumentImports imports)
    : IDocumentTelegramImportActivity
{
    public bool Enabled => imports.Enabled;

    public Task<string?> GetVerifiedBotUsernameAsync(Guid familyId, CancellationToken ct) =>
        db.Set<TelegramPairingRecord>().AsNoTracking()
            .Where(pairing => pairing.FamilyId == familyId && pairing.State == "Verified")
            .Select(pairing => pairing.BotUsername).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<DocumentTelegramImportItem>> GetRecentAsync(Guid familyId, Guid userId,
        Guid personId, CancellationToken ct) =>
        await db.Set<TelegramDocumentImportRecord>().AsNoTracking()
            .Where(import => import.FamilyId == familyId && import.UserId == userId && import.PersonId == personId)
            .OrderByDescending(import => import.CapturedAtUtc).Take(20)
            .Select(import => new DocumentTelegramImportItem(import.DocumentId, import.State,
                import.IndexState, import.CapturedAtUtc)).ToListAsync(ct);
}
