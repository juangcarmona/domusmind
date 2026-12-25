using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

internal sealed class DocumentIndexObserver(IDomusMindDbContext db, IDocumentTextExtractor extractor,
    IDocumentIndexWriteLock serialization, TimeProvider time, IYakerClient? yaker = null, DocumentKnowledgeWork? work = null)
{
    internal const int BatchSize = 3;

    public async Task ObserveBatchAsync(CancellationToken ct)
    {
        if (work is not null) await work.ProcessAsync(ct);
        if (yaker is null) return;

        var now = time.GetUtcNow().UtcDateTime;
        var due = await Eligible().AsNoTracking()
            .Where(x => x.LastObservedAtUtc == null || x.LastObservedAtUtc < now.AddSeconds(-5))
            .OrderBy(x => x.LastObservedAtUtc == null ? 0 : 1).ThenBy(x => x.LastObservedAtUtc)
            .ThenBy(x => x.DocumentId).Take(BatchSize).ToListAsync(ct);
        foreach (var candidate in due)
        {
            await using var mutation = await serialization.AcquireAsync(candidate.DocumentId.Value, ct);
            var index = await Eligible().SingleOrDefaultAsync(x => x.DocumentId == candidate.DocumentId
                && x.OperationId == candidate.OperationId && x.LastObservedAtUtc == candidate.LastObservedAtUtc, ct);
            if (index?.OperationId is not { } operationId) continue;
            var family = new FamilyId(index.FamilyId);
            if (!await db.Set<HouseholdDocument>().AnyAsync(x => x.Id == index.DocumentId && x.FamilyId == family, ct))
                continue;

            index.MarkObservationAttempt(time.GetUtcNow().UtcDateTime);
            await db.SaveChangesAsync(ct);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            try
            {
                var operation = await yaker.GetOperationAsync(operationId, timeout.Token);
                if (operation.Id != operationId || !index.Matches(operation) ||
                    !await Eligible().AnyAsync(x => x.DocumentId == index.DocumentId && x.OperationId == operationId, ct))
                    continue;

                index.Observe(operation.Id, operation.State);
                await db.SaveChangesAsync(ct);
            }
            catch (Exception ex) when (SearchDocumentContent.IsUnavailable(ex, ct))
            {
                // Transport failure leaves the admitted operation eligible for a subsequent sweep.
            }
        }
    }

    private IQueryable<DocumentContentIndex> Eligible() => db.Set<DocumentContentIndex>()
        .Where(index => index.State == "pending" && index.OperationId != null && index.Profile == extractor.Profile
            && db.Set<HouseholdDocument>().Any(document => document.Id == index.DocumentId && document.DeletedAtUtc == null
                && (!index.RequiresTelegramSearchConsent || document.TelegramGroupSearchAllowed
                    && document.TelegramShareFileRevisionId == index.FileId)
                && document.Revisions.OrderByDescending(file => file.Number).Take(1)
                    .Any(file => file.Id == index.FileId && file.Number == index.FileRevision)));
}
