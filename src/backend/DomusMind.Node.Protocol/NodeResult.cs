using System.Text.Json.Serialization;

namespace DomusMind.Node.Protocol;

[JsonConverter(typeof(JsonStringEnumConverter<NodeResultStatus>))]
public enum NodeResultStatus
{
    Succeeded,
    Refused,
    Failed,
    Unknown
}

/// <summary>Version and SHA-256 of the local policy file. Never its contents.</summary>
public sealed record PolicyInfo(string Version, string Hash);

/// <summary>What the node reports for one request. Carries the source and the node clock time of the observation.</summary>
public sealed record NodeResult(
    string RequestId,
    string IdempotencyKey,
    NodeResultStatus Status,
    string? ReasonCode,
    Dictionary<string, string> Values,
    string Source,
    DateTimeOffset ObservedAt,
    PolicyInfo Policy);
