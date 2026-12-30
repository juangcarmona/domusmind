using System.Text.Json;
using DomusMind.Domain.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Application never acquires private review access merely from an application grant.</summary>
internal sealed class ApplicationPreparationEvidence(OperationDbContext db, IRepositoryOperatorProfile profile,
    OperatorRepositoryAccess review, IRepositoryPreparationWork work)
{
    internal async Task<PreparedApplicationEvidence?> ReadAsync(Guid id, Guid owner, Guid nodeId, CancellationToken ct)
    {
        if (profile.Current(owner) is not { } current || current.NodeId != nodeId || !await review.PermittedAsync(nodeId, ct)) return null;
        var preparation = await db.RepositoryPreparations.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id && p.OwnerAccountId == owner
            && p.NodeId == nodeId && p.ProfileRevision == current.Revision, ct);
        if (preparation is not { ConfirmedAt: not null, ArtifactJson: not null, ArtifactSha256: not null, ArtifactExecutionId: not null }) return null;
        var execution = await db.Executions.AsNoTracking().SingleOrDefaultAsync(e => e.RootWorkId == preparation.RootWorkId
            && e.OwnerId == owner && e.ExecutorNodeId == nodeId && e.Id == preparation.ArtifactExecutionId, ct);
        if (execution is not { ProfileId: RepositoryPreparationProtocol.Profile, State: ExecutionState.Succeeded, ProcessStopped: true, EvidenceJson: not null }
            || await work.ReadAsync(preparation.RootWorkId, id, owner, ct) is not { Status: "completed", Cancelled: false }) return null;
        var artifact = JsonSerializer.Deserialize(preparation.ArtifactJson, RepositoryPreparationJson.Default.RepositoryPreparationArtifact);
        return RepositoryApplicationRules.Eligible(artifact) && artifact!.ExecutionId == execution.Id
            ? new(preparation, artifact) : null;
    }
}
internal sealed record PreparedApplicationEvidence(RepositoryPreparation Preparation, RepositoryPreparationArtifact Artifact);
