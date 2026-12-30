using System.Text.Json.Serialization;

namespace DomusMind.Node.Protocol;

/// <summary>Separate, disabled-by-default preparation contract; diagnosis v1 is unchanged.</summary>
public static class RepositoryPreparationProtocol
{
    public const int Version = 1;
    public const string Profile = "suricata-repository-v1";
    public const string RuntimeImage = "sha256:9f60923c6b0961e6e7a5e3bae0bc73e5dc9b995f51900b31588cfc130a0cac17";
    public const string WorkspaceMarker = ".domusmind-preparation";
    public const string TestCommand = "node --test /recipe/tests.mjs";
    public const int MaximumFiles = 32;
    public const int MaximumFileBytes = 16384;
    public const int MaximumSourceBytes = MaximumFiles * MaximumFileBytes;
    public const long WorkspaceBytes = 8 * 1024 * 1024;
    public const int WorkspaceInodes = 256;
    public const int MaximumRetained = 16;
    public const int MaximumArtifactBytes = 8 * 1024 * 1024;
    public const int ArtifactChunkBytes = 65536;
}

public sealed record RepositorySourceFile(string Path, string Content);

/// <summary>Administrator-enrolled immutable export, never a request-selected host path or clone URL.</summary>
public sealed record RepositorySourceSnapshot(int Version, Guid WorkspaceId, string RepositoryFullName, long RepositoryId,
    string BaseRevision, string TestRecipeId, string TestRecipeSha256, string[] AllowedPaths, RepositorySourceFile[] Files);

public sealed record PreparedFileChange(string Path, string Kind, string? BeforeSha256, string? AfterSha256,
    string? Before, string? After);

/// <summary>Only the trusted test runner can supply this observation. Engine claims belong elsewhere.</summary>
public sealed record PreparationTestObservation(string RecipeSha256, string Outcome, int? ExitCode,
    DateTimeOffset? StartedAt, DateTimeOffset? FinishedAt, string? OutputSha256, string? Command = null);

public sealed record RepositoryPreparationArtifact(int Version, Guid ExecutionId, Guid WorkspaceId, string RepositoryFullName,
    long RepositoryId, string BaseRevision, string SourceSha256, string Profile, string[] AllowedPaths,
    PreparedFileChange[] Changes, string[] UntrackedPaths, PreparationTestObservation Test, string? UnverifiedEngineClaims);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(RepositoryPreparationDelivery))]
[JsonSerializable(typeof(RepositoryPreparationOffer))]
[JsonSerializable(typeof(RepositoryLauncherBinding))]
[JsonSerializable(typeof(RepositoryLauncherAvailability))]
[JsonSerializable(typeof(RepositoryWorkerInput))]
[JsonSerializable(typeof(RepositoryEngineQuestion))]
[JsonSerializable(typeof(RepositoryArtifactUpload))]
[JsonSerializable(typeof(RepositoryArtifactHeader))]
[JsonSerializable(typeof(RepositoryArtifactAccepted))]
[JsonSerializable(typeof(RepositoryArtifactReference))]
[JsonSerializable(typeof(PreparationTestObservation))]
[JsonSerializable(typeof(RepositoryWorkspaceMetadata))]
[JsonSerializable(typeof(RepositoryWorkspaceAvailability))]
[JsonSerializable(typeof(RepositorySourceSnapshot))]
[JsonSerializable(typeof(RepositoryPreparationArtifact))]
public sealed partial class RepositoryPreparationJson : JsonSerializerContext;

public sealed record RepositoryFileIdentity(string Path, string Sha256);

/// <summary>Availability metadata only: no source body, host path, clone URL or authority grant.</summary>
public sealed record RepositoryWorkspaceMetadata(int Version, Guid WorkspaceId, string RepositoryFullName, long RepositoryId,
    string BaseRevision, string SourceSha256, string TestRecipeId, string TestRecipeSha256,
    string[] AllowedPaths, RepositoryFileIdentity[] Files);

public sealed record RepositoryWorkspaceAvailability(int ProtocolVersion, bool Ready, string Profile, string EngineVersion,
    string EngineSha256, string PolicyHash, RepositoryWorkspaceMetadata? Workspace, string RuntimeSha256 = "");

public sealed record RepositoryPreparationOffer(NodeExecutionOffer Execution, Guid WorkspaceId, string SourceSha256,
    string RuntimeSha256, string PolicyHash, string TestRecipeSha256);
public sealed record RepositoryPreparationDelivery(int ProtocolVersion, RepositoryPreparationOffer? Offer);
public sealed record RepositoryLauncherBinding(Guid WorkspaceId, string SourceSha256, string RuntimeSha256);
public sealed record RepositoryLauncherAvailability(bool Ready, RepositoryWorkspaceMetadata? Workspace, string RuntimeSha256);
public sealed record RepositoryWorkerInput(string Question, RepositorySourceSnapshot Source, Guid ExecutionId = default);
public sealed record RepositoryArtifactUpload(long Generation, string ArtifactSha256, RepositoryPreparationArtifact Artifact);

public sealed record RepositoryEngineQuestion(string Question, string[] AllowedPaths, string RepositoryFullName, string BaseRevision);

public sealed record RepositoryArtifactHeader(int Length, string Sha256);

public sealed record RepositoryArtifactAccepted(bool ReceiptAttached);
public sealed record RepositoryArtifactReference(Guid PreparationId, string ArtifactSha256, int ChangedFiles, string TestOutcome, int? TestExitCode);
