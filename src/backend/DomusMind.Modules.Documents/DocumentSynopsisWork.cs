using DomusMind.Modules.Documents.Contracts;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Documents;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

internal sealed class DocumentSynopsisWork(IDomusMindDbContext db, DocumentAccess access, IDocumentStorage storage,
    IDocumentWriteLock writeLock, IDocumentSynopsisInput input, TimeProvider time, IDocumentSynopsisGenerator? generator = null)
{
    public async Task ProcessAsync(CancellationToken ct)
    {
        if (generator is null || !storage.IsEnabled || !storage.IsAvailable) return;
        var now = time.GetUtcNow().UtcDateTime;
        var due = await db.Set<DocumentSynopsis>().AsNoTracking().Where(s => s.Source == "automatic"
            && (s.State == "pending" || s.State == "unavailable" || s.State == "processing") && s.NextAttemptAtUtc <= now)
            .OrderBy(s => s.NextAttemptAtUtc).ThenBy(s => s.FileId).Take(2).ToListAsync(ct);
        foreach (var row in due)
        {
            ct.ThrowIfCancellationRequested();
            // Each claim gets its own full lease and version. An expired owner cannot
            // finalize a later claim even when the file and document are unchanged.
            var claimedAt = time.GetUtcNow().UtcDateTime;
            var claim = await db.Set<DocumentSynopsis>().Where(s => s.FileId == row.FileId && s.Version == row.Version
                && s.Source == "automatic" && s.NextAttemptAtUtc == row.NextAttemptAtUtc && s.State == row.State)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.State, "processing")
                    .SetProperty(s => s.NextAttemptAtUtc, claimedAt.AddMinutes(2))
                    .SetProperty(s => s.Attempts, s => s.Attempts + 1).SetProperty(s => s.Version, s => s.Version + 1), ct);
            if (claim != 1) continue;
            row.Version++;
            var document = await Current(row, ct);
            if (document is null) { await Finish(row, "stale", null, ct); continue; }
            var policy = PolicyVersion(row);
            GeneratedDocumentSynopsis? result = null;
            var state = "unavailable";
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(75));
                using var original = storage.OpenPdf(row.FamilyId, row.FileId);
                var pages = await input.ReadAsync(original, timeout.Token);
                // Recheck after rendering, before disclosing bytes to the approved local workload.
                var beforeSend = await Current(row, timeout.Token);
                if (beforeSend?.Version != document.Version || PolicyVersion(row) != policy) state = "pending";
                else
                {
                    result = await generator.GenerateAsync(row.FamilyId, row.DocumentId.Value, row.FileId, pages, timeout.Token);
                    if (result is { Status: "unreadable", Text: null }) state = "unreadable";
                    else if (result is { Status: "ready", Text: { Length: > 0 and <= 240 } text }
                        && !string.IsNullOrWhiteSpace(text) && !text.Any(char.IsControl)
                        && result.Profile is { Length: > 0 and <= 100 }) state = "ready";
                }
            }
            catch (DocumentException ex) when (ex.Code == "document_synopsis_too_large") { state = "too_large"; }
            catch (Exception ex) when (ex is IOException or HttpRequestException or InvalidDataException
                || ex is OperationCanceledException && !ct.IsCancellationRequested) { }

            await using var tx = await writeLock.BeginAsync(row.FamilyId, ct);
            var current = await Current(row, ct);
            if (current is null) { state = "stale"; result = null; }
            else if (current.Version != document.Version || PolicyVersion(row) != policy) { state = "pending"; result = null; }
            await Finish(row, state, result, ct);
            await tx.CommitAsync(ct);
        }
    }

    private Task<HouseholdDocument?> Current(DocumentSynopsis row, CancellationToken ct) =>
        access.Active(row.FamilyId).AsNoTracking().Where(d => d.Id == row.DocumentId && d.ExternalUrl == null
            && d.Revisions.OrderByDescending(r => r.Number).Select(r => r.Id).First() == row.FileId)
            .SingleOrDefaultAsync(ct);

    private long PolicyVersion(DocumentSynopsis row) => storage.AccessSnapshots(row.FamilyId)
        .SingleOrDefault(s => s.DocumentId == row.DocumentId.Value)?.Version ?? 0;

    private Task<int> Finish(DocumentSynopsis row, string state, GeneratedDocumentSynopsis? result, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var retry = now.AddSeconds(Math.Min(900, 15 * Math.Pow(2, Math.Min(row.Attempts, 6))));
        return db.Set<DocumentSynopsis>().Where(s => s.FileId == row.FileId && s.Source == "automatic"
            && s.Version == row.Version && s.State == "processing")
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.State, state)
                .SetProperty(s => s.Text, state == "ready" ? result!.Text : null)
                .SetProperty(s => s.Profile, state is "ready" or "unreadable" ? result!.Profile : null)
                .SetProperty(s => s.GeneratedAtUtc, state is "ready" or "unreadable" ? now : (DateTime?)null)
                .SetProperty(s => s.NextAttemptAtUtc, retry).SetProperty(s => s.Version, s => s.Version + 1), ct);
    }
}
