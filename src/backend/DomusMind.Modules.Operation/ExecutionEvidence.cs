using System.Globalization;
using DomusMind.Agents.Contracts;
using DomusMind.Node.Protocol;

namespace DomusMind.Modules.Operation;

/// <summary>Only the three original readings fit the evidence-only artifact; CLI text cannot supply node facts.</summary>
internal static class ExecutionEvidence
{
    internal static bool IsValid(Guid executionId, string nodeName, NodeResult[]? evidence)
    {
        if (evidence is null || evidence.Length != OperatorNodeWork.Readings.Count) return false;
        foreach (var capability in OperatorNodeWork.Readings)
        {
            var id = $"{executionId:N}:{capability}";
            var matching = evidence.Where(e => e is not null && e.RequestId == id).ToArray();
            if (matching.Length != 1) return false;
            var reading = matching[0];
            if (reading.IdempotencyKey != id || reading.Source != $"node:{nodeName}/{capability}"
                || !Enum.IsDefined(reading.Status) || reading.Values is null || reading.Policy is null
                || reading.Policy.Version is not { Length: > 0 and <= 64 } || reading.Policy.Version.Any(char.IsControl)
                || reading.Policy.Hash is null || reading.Policy.Hash.Length != 0 && (reading.Policy.Hash.Length != 64 || !reading.Policy.Hash.All(char.IsAsciiHexDigit))
                || reading.ReasonCode is { Length: > 64 }) return false;
            string[] keys = capability switch
            {
                NodeCatalogue.Memory => ["totalBytes", "availableBytes"],
                NodeCatalogue.Load => ["load1", "load5", "load15"],
                _ => ["uptimeSeconds"]
            };
            if (reading.Status != NodeResultStatus.Succeeded)
            {
                if (reading.Values.Count != 0) return false;
                continue;
            }
            if (reading.Values.Count != keys.Length || keys.Any(k => !reading.Values.ContainsKey(k))) return false;
            foreach (var value in reading.Values.Values)
                if (value is not { Length: > 0 and <= 32 } || !double.TryParse(value, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number) || number < 0) return false;
        }
        return true;
    }
}
