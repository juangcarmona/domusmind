using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal sealed class RepositoryPreparationAuthority(OperationDbContext db, IRepositoryOperatorProfile profile,
    OperatorRepositoryAccess access, IConfirmedRepositoryPreparations confirmations) : IRepositoryPreparationAuthority
{
    public async Task<ConfirmedRepositoryPreparation?> CurrentAsync(Guid preparationId, Guid rootWorkId, Guid ownerAccountId,
        Guid nodeId, Guid profileRevision, string specificationDigest, CancellationToken ct)
    {
        var confirmed = await confirmations.ReadAsync(preparationId, ct);
        if (confirmed is null || confirmed.RootWorkId != rootWorkId || confirmed.OwnerAccountId != ownerAccountId
            || confirmed.NodeId != nodeId || confirmed.ProfileRevision != profileRevision || confirmed.SpecificationDigest != specificationDigest
            || profile.Current(ownerAccountId) is not { } current || current.NodeId != nodeId || current.Revision != profileRevision
            || await access.EnrollmentAsync(nodeId, ct, requireFresh: false) is not { } enrollment) return null;
        var stored = await db.RepositoryPreparations.AsNoTracking().SingleAsync(p => p.Id == preparationId, ct);
        var capability = await db.Capabilities.AsNoTracking().Where(c => c.Id == RepositoryPreparationProtocol.Profile)
            .Select(c => c.DefinitionHash).SingleOrDefaultAsync(ct);
        if (capability is null) return null;
        var scope = PreparationPreview.Scope(current, enrollment, capability, confirmed.Question);
        return PreparationPreview.Digest(preparationId, rootWorkId, ownerAccountId, stored.ExpiresAt,
            JsonSerializer.Serialize(scope, PreparationPreview.Json)) == specificationDigest ? confirmed : null;
    }
}
