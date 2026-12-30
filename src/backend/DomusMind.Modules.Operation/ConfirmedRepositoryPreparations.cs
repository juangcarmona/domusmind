using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal sealed class ConfirmedRepositoryPreparations(OperationDbContext db) : IConfirmedRepositoryPreparations
{
    public async Task<ConfirmedRepositoryPreparation?> ReadAsync(Guid preparationId, CancellationToken ct)
    {
        var row = await db.RepositoryPreparations.AsNoTracking().Where(p => p.Id == preparationId && p.ConfirmedAt != null)
            .Select(p => new { p.Id, p.RootWorkId, p.OwnerAccountId, p.NodeId, p.ProfileRevision, p.SpecificationDigest,
                p.WorkNotAfter, p.PreviewJson }).SingleOrDefaultAsync(ct);
        if (row?.WorkNotAfter is not { } deadline) return null;
        using var preview = JsonDocument.Parse(row.PreviewJson);
        if (!preview.RootElement.TryGetProperty("question", out var question) || question.ValueKind != JsonValueKind.String
            || question.GetString() is not { Length: > 0 and <= 4096 } text) return null;
        return new(row.Id, row.RootWorkId, row.OwnerAccountId, row.NodeId, row.ProfileRevision,
            row.SpecificationDigest, deadline, text);
    }
}
