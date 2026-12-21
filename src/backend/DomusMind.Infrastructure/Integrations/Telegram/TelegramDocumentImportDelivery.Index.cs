using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed partial class TelegramDocumentImportDelivery
{
    private async Task ObservePendingIndexAsync(DateTime now, CancellationToken ct)
    {
        if (!configuration.GetValue<bool>("Telegram:DocumentGroupSearchEnabled")) return;
        var pending = await db.Set<TelegramDocumentImportRecord>().AsNoTracking()
            .Where(x => x.ProcessOwnerId == process.Id && x.ExpiresAtUtc > now && x.DocumentId != null
                && x.AllowGroupSearch && x.IndexState == "pending")
            .OrderBy(x => x.IndexLastObservedAtUtc == null ? 0 : 1)
            .ThenBy(x => x.IndexLastObservedAtUtc)
            .ThenBy(x => x.CapturedAtUtc).ThenBy(x => x.Id).Take(3).ToListAsync(ct);
        foreach (var import in pending)
        {
            // A slow or unreachable operation yields its slot to the next oldest observation.
            var claimed = await db.Set<TelegramDocumentImportRecord>()
                .Where(x => x.Id == import.Id && x.State == import.State && x.ProcessOwnerId == process.Id
                    && x.IndexState == "pending" && x.IndexLastObservedAtUtc == import.IndexLastObservedAtUtc)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.IndexLastObservedAtUtc, now), ct);
            if (claimed != 1) continue;

            var id = new DocumentId(import.DocumentId!.Value);
            var expectedFile = await db.Set<HouseholdDocument>().AsNoTracking().Where(document => document.Id == id
                    && document.FamilyId == new FamilyId(import.FamilyId) && document.OwnerId == new MemberId(import.PersonId)
                    && document.TelegramPairingId == import.PairingId && document.TelegramPairingGeneration == import.PairingGeneration
                    && document.TelegramGroupSearchAllowed)
                .Select(x => x.TelegramShareFileRevisionId).SingleOrDefaultAsync(ct);

            if (expectedFile is not { } exactFile || await imports.AuthorityAsync(import, checkLiveAudience: false, ct) is null)
            {
                await UpdateIndexStatusAsync(import.Id, "stale", ct);
                continue;
            }

            var index = await db.Set<DocumentContentIndex>().AsNoTracking().SingleOrDefaultAsync(x => x.DocumentId == id
                && x.FamilyId == import.FamilyId && x.FileId == exactFile, ct);
            if (index?.OperationId is null)
            {
                await UpdateIndexStatusAsync(import.Id, "unavailable", ct);
                continue;
            }

            try
            {
                var result = await commands.Dispatch(new RefreshDocumentContentIndexCommand(import.FamilyId,
                    import.UserId, id.Value, index.FileRevision), ct);
                if (result.State is "ready" or "failed" or "stale" or "disabled")
                    await UpdateIndexStatusAsync(import.Id, result.State, ct);
            }
            catch (DocumentException ex) when (ex.Status is 403 or 404)
            {
                await UpdateIndexStatusAsync(import.Id, "stale", ct);
            }
            catch (DocumentException ex) when (ex.Status == 503)
            {
                // A temporary transport failure leaves the existing operation eligible until expiry.
            }
        }
    }

    private Task<int> UpdateIndexStatusAsync(Guid id, string state, CancellationToken ct) =>
        db.Set<TelegramDocumentImportRecord>().Where(x => x.Id == id && x.ProcessOwnerId == process.Id && x.IndexState == "pending")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.IndexState, state), ct);
}
