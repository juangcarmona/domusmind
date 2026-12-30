using System.Text.Json;
using DomusMind.Domain.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Node.Protocol;

namespace DomusMind.Modules.Operation;

internal static class ApplicationPreview
{
    internal static RepositoryApplicationScope? Scope(ApplicationOperatorProfile profile, ApplicationEnrollment enrollment,
        PreparedApplicationEvidence prepared, string capabilityHash, bool admission)
    {
        var t = enrollment.Target; var artifact = prepared.Artifact; var change = artifact.Changes[0];
        if (artifact.RepositoryFullName != t.RepositoryFullName || artifact.RepositoryId != t.RepositoryId || artifact.BaseRevision != t.BaseRevision
            || change.Path != t.SourcePath || admission && change.BeforeSha256 != t.CurrentSha256) return null;
        return new(prepared.Preparation.Id, artifact.ExecutionId, prepared.Preparation.ArtifactSha256!, enrollment.NodeId,
            enrollment.NodeName, profile.Revision, t.TargetId, t.Revision, t.Label, t.RepositoryFullName, t.RepositoryId, t.BaseRevision,
            t.SourcePath, change.BeforeSha256!, change.AfterSha256!, change.Before!, change.After!, RepositoryApplicationProtocol.Operation,
            enrollment.PolicyHash, t.RuntimeSha256, capabilityHash, RepositoryApplicationProtocol.DeliverySeconds,
            RepositoryApplicationProtocol.MaximumRuntimeSeconds, RepositoryApplicationProtocol.MaximumFileBytes);
    }
    internal static string Digest(Guid id, Guid rootId, Guid owner, DateTimeOffset expiresAt, string scopeJson) =>
        OperationHash.Sha256($"repository-application-v1|{id:N}|{rootId:N}|{owner:N}|{expiresAt.UtcTicks - expiresAt.UtcTicks % 10}|{scopeJson}");
    internal static RepositoryApplicationPreview View(RepositoryApplication p) => new(p.Id, p.SpecificationDigest, p.ExpiresAt,
        JsonSerializer.Deserialize<RepositoryApplicationScope>(p.PreviewJson, PreparationPreview.Json)
            ?? throw new InvalidDataException("Stored application preview is invalid."), p.ConfirmedAt is not null, p.ConfirmedAt is null ? null : p.RootWorkId);
}
