using System.Text.Json.Serialization;
using System.Text.Json.Nodes;

namespace DomusMind.Node.Protocol;

/// <summary>Separate versioned transport: old reading/action polls cannot claim an engine run.</summary>
public static class NodeExecutionProtocol
{
    public const int Version = 1;
    public const string Profile = "suricata-evidence-v1";
    public const string Engine = "opencode";
    public const string EngineVersion = "2.1.0";
    public const string ModelAlias = "diagnosis";
    public const string EngineSha256 = "2784487050196257e6dcdb91e57a766c47d0c76a9a9e1523309842a25a083c12";
    public const int MaximumInstructionCharacters = 4096;
    public const int MaximumInterpretationCharacters = 16384;
    public const int MaximumEvents = 128;
    public const int LeaseSeconds = 15;
    public const int ReadinessSeconds = 15;
    public const int MaximumRuntimeSeconds = 60;
    public const int MaximumCompletionTokens = 2048;
    public const int CpuLimit = 1;
    public const long MemoryLimitBytes = 1073741824;
    public const int ProcessLimit = 128;
    public const long HomeLimitBytes = 67108864;
    public const long TemporaryLimitBytes = 134217728;
    public const string RuntimeImage = "sha256:f3690d9da7fcdea20facb2f14f08cbd0f6e442164d8b4bae44f11e850597b48f";
    public const string AvailabilityPath = "/node/execution/v1/availability";
    public const string ClaimPath = "/node/execution/v1/claim";

    public static bool Supports(NodeExecutionPoll poll) => poll.ProtocolVersion == Version
        && poll.Profile == Profile && poll.EngineVersion == EngineVersion;
}

public sealed record NodeExecutionPoll(int ProtocolVersion, string Profile, string EngineVersion);

public sealed record NodeExecutionAvailability(int ProtocolVersion, string Profile, string EngineVersion,
    string EngineSha256, string PolicyHash, bool Ready);

public sealed record NodeExecutionStopped(long Generation);

public sealed record NodeExecutionRecovery(Guid ExecutionId, long Generation, string State,
    bool StopRequested, bool ProcessStopped, long AcknowledgedSequence);

public sealed record NodeExecutionOffer(Guid ExecutionId, long Generation, Guid TargetNodeId,
    string Profile, string EngineVersion, string SpecificationDigest, string Instruction,
    DateTimeOffset LeaseUntil, DateTimeOffset NotAfter);

public sealed record NodeExecutionDelivery(int ProtocolVersion, NodeExecutionOffer? Offer);

public sealed record NodeExecutionHeartbeat(long Generation, long LastAcknowledgedSequence);

public sealed record NodeExecutionContinuation(bool Continue, bool StopRequested, DateTimeOffset? LeaseUntil,
    long AcknowledgedSequence);

public sealed record NodeExecutionEvent(long Sequence, long Generation, string State, bool ProcessStopped,
    DateTimeOffset ObservedAt);

public sealed record NodeExecutionAcknowledgement(long Sequence);

public sealed record NodeExecutionModelRequest(long Generation, JsonObject Request);

/// <summary>A bounded final artifact, separate from progress metadata. Facts retain the ordinary node result contract.</summary>
public sealed record NodeExecutionArtifact(long Generation, NodeResult[] Evidence, string Interpretation);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(NodeExecutionPoll))]
[JsonSerializable(typeof(NodeExecutionAvailability))]
[JsonSerializable(typeof(NodeExecutionStopped))]
[JsonSerializable(typeof(NodeExecutionRecovery[]))]
[JsonSerializable(typeof(NodeExecutionDelivery))]
[JsonSerializable(typeof(NodeExecutionOffer))]
[JsonSerializable(typeof(NodeExecutionHeartbeat))]
[JsonSerializable(typeof(NodeExecutionContinuation))]
[JsonSerializable(typeof(NodeExecutionEvent))]
[JsonSerializable(typeof(NodeExecutionAcknowledgement))]
[JsonSerializable(typeof(NodeExecutionModelRequest))]
[JsonSerializable(typeof(NodeResult[]))]
[JsonSerializable(typeof(NodeExecutionArtifact))]
public sealed partial class NodeExecutionJson : JsonSerializerContext;
