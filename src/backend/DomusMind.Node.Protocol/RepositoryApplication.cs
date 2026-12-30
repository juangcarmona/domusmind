using System.Text.Json.Serialization;

namespace DomusMind.Node.Protocol;

/// <summary>One fixed file replacement. No engine, provider, executable or host path crosses this contract.</summary>
public static class RepositoryApplicationProtocol
{
    public const int Version = 1;
    public const string Profile = "suricata-apply-file-v1";
    public const string Operation = "replace-repository-file-v1";
    public const int MaximumFileBytes = 16384;
    public const int MaximumRetained = 32;
    public const int MaximumRuntimeSeconds = 10;
    public const int DeliverySeconds = 30;
    public const int WorkSeconds = 60;
    public const string StagingDirectoryName = ".domusmind-application";
}

public sealed record RepositoryApplicationTarget(int Version, Guid TargetId, Guid Revision, string Label,
    string RepositoryFullName, long RepositoryId, string BaseRevision, string SourcePath, string CurrentSha256, string RuntimeSha256);
public sealed record RepositoryApplicationAvailability(int ProtocolVersion, bool Ready, string Profile, string PolicyHash,
    RepositoryApplicationTarget? Target);
public sealed record RepositoryApplicationOffer(NodeExecutionOffer Execution, Guid PreparationExecutionId, string ArtifactSha256,
    Guid TargetId, Guid TargetRevision, string RuntimeSha256, string PolicyHash, string BeforeSha256, string AfterSha256);
public sealed record RepositoryApplicationDelivery(int ProtocolVersion, RepositoryApplicationOffer? Offer);
public sealed record RepositoryApplicationBinding(Guid PreparationExecutionId, string ArtifactSha256, Guid TargetId, Guid TargetRevision,
    string RuntimeSha256, string BeforeSha256, string AfterSha256);
public sealed record RepositoryApplicationReceipt(int Version, Guid ExecutionId, long Generation, Guid PreparationExecutionId,
    string ArtifactSha256, Guid TargetId, Guid TargetRevision, string BaseRevision, string SourcePath,
    string BeforeSha256, string AfterSha256, string? ObservedSha256, string? ObservedBaseRevision,
    string Outcome, bool OperationFinished, DateTimeOffset ObservedAt);
public sealed record RepositoryApplicationReceiptUpload(long Generation, RepositoryApplicationReceipt Receipt);
public sealed record RepositoryApplicationReceiptAccepted(bool ReceiptAttached);
public sealed record RepositoryApplicationIntent(int Version, Guid ExecutionId, long Generation, string SpecificationDigest,
    RepositoryApplicationBinding Binding, RepositoryApplicationTarget Target, DateTimeOffset CreatedAt);

public static class RepositoryApplicationRules
{
    public static bool Binding(RepositoryApplicationBinding? b) => b is not null && b.PreparationExecutionId != Guid.Empty
        && b.TargetId != Guid.Empty && b.TargetRevision != Guid.Empty && RepositoryWorkspaceRules.Hex(b.ArtifactSha256, 64)
        && RepositoryWorkspaceRules.Hex(b.RuntimeSha256, 64) && RepositoryWorkspaceRules.Hex(b.BeforeSha256, 64)
        && RepositoryWorkspaceRules.Hex(b.AfterSha256, 64) && b.BeforeSha256 != b.AfterSha256;

    public static bool Eligible(RepositoryPreparationArtifact? artifact) => RepositoryArtifactRules.Valid(artifact)
        && artifact!.Changes is [ { Kind: "modified", Before: not null, After: not null } ]
        && artifact.UntrackedPaths.Length == 0 && artifact.Test.Outcome == "exited" && artifact.Test.ExitCode == 0;

    public static bool Target(RepositoryApplicationTarget? t) => t is not null && t.Version == 1 && t.TargetId != Guid.Empty
        && t.Revision != Guid.Empty && t.Label is { Length: > 0 and <= 100 } && !t.Label.Any(char.IsControl)
        && RepositoryWorkspaceRules.RepositoryName(t.RepositoryFullName) && t.RepositoryId > 0
        && RepositoryWorkspaceRules.Hex(t.BaseRevision, 40) && RepositoryWorkspaceRules.SafeRelativePath(t.SourcePath)
        && t.SourcePath.Contains('/') && RepositoryWorkspaceRules.Hex(t.CurrentSha256, 64) && RepositoryWorkspaceRules.Hex(t.RuntimeSha256, 64);

    public static bool Receipt(RepositoryApplicationReceipt? r) => r is not null && r.Version == 1 && r.ExecutionId != Guid.Empty
        && r.Generation > 0 && r.PreparationExecutionId != Guid.Empty && r.TargetId != Guid.Empty && r.TargetRevision != Guid.Empty
        && RepositoryWorkspaceRules.Hex(r.ArtifactSha256, 64) && RepositoryWorkspaceRules.Hex(r.BaseRevision, 40)
        && RepositoryWorkspaceRules.SafeRelativePath(r.SourcePath) && RepositoryWorkspaceRules.Hex(r.BeforeSha256, 64)
        && RepositoryWorkspaceRules.Hex(r.AfterSha256, 64) && r.BeforeSha256 != r.AfterSha256
        && (r.ObservedSha256 is null || RepositoryWorkspaceRules.Hex(r.ObservedSha256, 64))
        && (r.ObservedBaseRevision is null || RepositoryWorkspaceRules.Hex(r.ObservedBaseRevision, 40))
        && r.ObservedAt != default && (r.Outcome switch
        {
            "applied" => r.OperationFinished && r.ObservedSha256 == r.AfterSha256 && r.ObservedBaseRevision == r.BaseRevision,
            "refused" => r.OperationFinished,
            "unknown" => true,
            _ => false
        });
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(RepositoryApplicationTarget))]
[JsonSerializable(typeof(RepositoryApplicationAvailability))]
[JsonSerializable(typeof(RepositoryApplicationOffer))]
[JsonSerializable(typeof(RepositoryApplicationDelivery))]
[JsonSerializable(typeof(RepositoryApplicationBinding))]
[JsonSerializable(typeof(RepositoryApplicationReceipt))]
[JsonSerializable(typeof(RepositoryApplicationReceiptUpload))]
[JsonSerializable(typeof(RepositoryApplicationReceiptAccepted))]
[JsonSerializable(typeof(RepositoryApplicationIntent))]
public sealed partial class RepositoryApplicationJson : JsonSerializerContext;
