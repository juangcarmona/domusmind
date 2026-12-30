using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace DomusMind.Node.Protocol;

/// <summary>Private node/launcher messages. Paths, images, executables, credentials and arbitrary arguments do not exist here.</summary>
public sealed record LocalExecutionMessage(int Version, string Kind, Guid ExecutionId, long Generation, string Profile,
    string? SpecificationDigest = null, string? Question = null, NodeResult[]? Evidence = null,
    int? LeaseMilliseconds = null, int? CallId = null, int? StatusCode = null, string? Body = null,
    bool? Ready = null, bool? ProcessStopped = null, string? State = null);

public sealed record LocalModelRequest(string Nonce, JsonObject Request);
public sealed record LocalModelReply(int StatusCode, string Body);
public sealed record LocalEngineResult(bool Succeeded, string? Interpretation, string? FailureCode = null, int? EngineExitCode = null,
    string? FinishShape = null);
public sealed record NodeEvidenceBundle(string Question, NodeResult[] Readings);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(LocalExecutionMessage))]
[JsonSerializable(typeof(LocalModelRequest))]
[JsonSerializable(typeof(LocalModelReply))]
[JsonSerializable(typeof(LocalEngineResult))]
[JsonSerializable(typeof(NodeEvidenceBundle))]
public sealed partial class LocalExecutionJson : JsonSerializerContext;
