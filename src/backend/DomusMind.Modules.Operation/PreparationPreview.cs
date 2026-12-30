using System.Text.Json;
using DomusMind.Domain.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Node.Protocol;

namespace DomusMind.Modules.Operation;

/// <summary>The one representation shown to the operator and bound to the single-use confirmation.</summary>
internal static class PreparationPreview
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        { UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow };

    internal static RepositoryPreparationScope Scope(RepositoryOperatorProfile profile, RepositoryEnrollment enrollment,
        string capabilityHash, string question) => new(enrollment.NodeId, enrollment.NodeName, profile.Revision,
        enrollment.Workspace.WorkspaceId, enrollment.Workspace.RepositoryFullName, enrollment.Workspace.RepositoryId,
        enrollment.Workspace.BaseRevision, enrollment.Workspace.SourceSha256, enrollment.PolicyHash, enrollment.RuntimeHash, capabilityHash,
        NodeExecutionProtocol.EngineVersion, NodeExecutionProtocol.EngineSha256, enrollment.ModelName,
        enrollment.Workspace.TestRecipeId, enrollment.Workspace.TestRecipeSha256, RepositoryPreparationProtocol.TestCommand,
        enrollment.Workspace.AllowedPaths.Order(StringComparer.Ordinal).ToArray(), NodeExecutionProtocol.MaximumRuntimeSeconds,
        RepositoryPreparationProtocol.WorkspaceBytes, RepositoryPreparationProtocol.WorkspaceInodes,
        profile.ModelCallsLimit, profile.TokensLimit, question);

    internal static string Digest(Guid id, Guid rootId, Guid owner, DateTimeOffset expiresAt, string scopeJson) =>
        OperationHash.Sha256($"repository-preparation-v1|{id:N}|{rootId:N}|{owner:N}|{expiresAt.UtcTicks - expiresAt.UtcTicks % 10}|{scopeJson}");

    internal static RepositoryPreparationPreview View(RepositoryPreparation preparation) => new(preparation.Id,
        preparation.SpecificationDigest, preparation.ExpiresAt,
        JsonSerializer.Deserialize<RepositoryPreparationScope>(preparation.PreviewJson, Json)
            ?? throw new InvalidDataException("Stored preparation preview is invalid."),
        preparation.ConfirmedAt is not null, preparation.ConfirmedAt is not null ? preparation.RootWorkId : null);
}
