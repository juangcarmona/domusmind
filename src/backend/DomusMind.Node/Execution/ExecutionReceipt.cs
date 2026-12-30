using System.Text.Json.Serialization;

namespace DomusMind.Node.Execution;

/// <summary>Local intent, outside CLI mounts. Presence never authorizes another launch.</summary>
public sealed record ExecutionIntent(Guid ExecutionId, string SpecificationDigest, long Generation);

/// <summary>Bounded observed lifecycle information; no prompts, reasoning or arbitrary CLI output.</summary>
public sealed record ExecutionReceipt(long Sequence, long Generation, ExecutionStage Stage, DateTimeOffset ObservedAt);

[JsonConverter(typeof(JsonStringEnumConverter<ExecutionStage>))]
public enum ExecutionStage
{
    Reserved,
    Starting,
    Running,
    StopRequested,
    Succeeded,
    Failed,
    Refused,
    Cancelled,
    Unknown
}

[JsonSourceGenerationOptions(UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(ExecutionIntent))]
[JsonSerializable(typeof(ExecutionReceipt))]
[JsonSerializable(typeof(long))]
internal sealed partial class ExecutionJournalJson : JsonSerializerContext;
