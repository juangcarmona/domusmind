using System.Text.Json;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Closed, bounded input before any privileged staging or runtime operation.</summary>
internal static class LauncherRequest
{
    internal static bool HasIdentity(LocalExecutionMessage value) => value.Version == NodeExecutionProtocol.Version
        && value.Profile == NodeExecutionProtocol.Profile && value.ExecutionId != Guid.Empty && value.Generation > 0;

    internal static bool CanStart(LocalExecutionMessage value)
    {
        if (!HasIdentity(value) || value.Kind != "start" || value.SpecificationDigest is not { Length: 64 } digest
            || !digest.All(char.IsAsciiHexDigit) || value.Question is not { Length: > 0 and <= NodeExecutionProtocol.MaximumInstructionCharacters }
            || value.LeaseMilliseconds is not (> 0 and <= NodeExecutionProtocol.LeaseSeconds * 1000)
            || value.Evidence is not { Length: 3 } evidence || value.Body is not null || value.CallId is not null
            || value.StatusCode is not null || value.Ready is not null || value.ProcessStopped is not null || value.State is not null) return false;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var reading in evidence)
        {
            var prefix = value.ExecutionId.ToString("N") + ":";
            if (reading is null || reading.RequestId is null || !reading.RequestId.StartsWith(prefix, StringComparison.Ordinal)
                || reading.IdempotencyKey != reading.RequestId || reading.Status != NodeResultStatus.Succeeded
                || reading.ReasonCode is not null || reading.Source is not { Length: > 0 and <= 200 }
                || reading.Policy is not { Version.Length: > 0 and <= 100, Hash.Length: 64 }
                || !reading.Policy.Hash.All(char.IsAsciiHexDigit) || reading.Values is null
                || !seen.Add(reading.RequestId[prefix.Length..])) return false;
            var expected = reading.RequestId[prefix.Length..] switch
            {
                NodeCatalogue.Uptime => new[] { "uptimeSeconds" },
                NodeCatalogue.Load => ["load1", "load5", "load15"],
                NodeCatalogue.Memory => ["totalBytes", "availableBytes"],
                _ => []
            };
            if (expected.Length == 0 || reading.Values.Count != expected.Length || expected.Any(key =>
                !reading.Values.TryGetValue(key, out var text) || text is not { Length: > 0 and <= 64 }
                || !double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var number)
                || !double.IsFinite(number) || number < 0)) return false;
        }
        return JsonSerializer.SerializeToUtf8Bytes(new NodeEvidenceBundle(value.Question, evidence),
            LocalExecutionJson.Default.NodeEvidenceBundle).Length <= 32768;
    }
}
