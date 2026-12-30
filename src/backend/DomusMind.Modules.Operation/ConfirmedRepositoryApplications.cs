using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal sealed class ConfirmedRepositoryApplications(OperationDbContext db) : IConfirmedRepositoryApplications
{
    public async Task<ConfirmedRepositoryApplication?> ReadAsync(Guid applicationId, CancellationToken ct) =>
        await db.RepositoryApplications.AsNoTracking().Where(p => p.Id == applicationId && p.ConfirmedAt != null && p.WorkNotAfter != null)
            .Select(p => new ConfirmedRepositoryApplication(p.Id, p.RootWorkId, p.OwnerAccountId, p.NodeId, p.ProfileRevision,
                p.SpecificationDigest, p.WorkNotAfter!.Value)).SingleOrDefaultAsync(ct);
}
