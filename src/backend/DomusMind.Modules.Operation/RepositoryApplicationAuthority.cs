using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal sealed class RepositoryApplicationAuthority(OperationDbContext db, IRepositoryApplicationProfile profile,
    OperatorApplicationAccess access, ApplicationPreparationEvidence evidence, IConfirmedRepositoryApplications confirmations)
    : IRepositoryApplicationAuthority
{
    public async Task<ConfirmedRepositoryApplication?> CurrentAsync(Guid applicationId, Guid rootWorkId, Guid ownerAccountId,
        Guid nodeId, Guid profileRevision, string specificationDigest, CancellationToken ct)
    {
        var confirmed = await confirmations.ReadAsync(applicationId, ct);
        if (confirmed is null || confirmed.RootWorkId != rootWorkId || confirmed.OwnerAccountId != ownerAccountId || confirmed.NodeId != nodeId
            || confirmed.ProfileRevision != profileRevision || confirmed.SpecificationDigest != specificationDigest
            || profile.Current(ownerAccountId) is not { } current || current.NodeId != nodeId || current.Revision != profileRevision
            || await access.EnrollmentAsync(nodeId, ct, requireFresh: false) is not { } enrollment) return null;
        var stored = await db.RepositoryApplications.AsNoTracking().SingleAsync(p => p.Id == applicationId, ct);
        var prepared = await evidence.ReadAsync(stored.PreparationId, ownerAccountId, nodeId, ct);
        var capability = await db.Capabilities.AsNoTracking().Where(c => c.Id == RepositoryApplicationProtocol.Profile)
            .Select(c => c.DefinitionHash).SingleOrDefaultAsync(ct);
        if (capability is null || prepared is null || prepared.Preparation.ArtifactSha256 != stored.ArtifactSha256
            || ApplicationPreview.Scope(current, enrollment, prepared, capability, admission: false) is not { } scope) return null;
        // Expected new bytes do not revoke the executing operation. Identity, policy and the reviewed artifact remain bound.
        return ApplicationPreview.Digest(applicationId, rootWorkId, ownerAccountId, stored.ExpiresAt,
            JsonSerializer.Serialize(scope, PreparationPreview.Json)) == specificationDigest ? confirmed : null;
    }
}
