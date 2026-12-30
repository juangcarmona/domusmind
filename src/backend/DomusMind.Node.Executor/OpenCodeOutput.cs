using System.Text.Json.Nodes;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Only public final text is retained. Reasoning, tool output and CLI cost claims are discarded.</summary>
internal sealed class OpenCodeOutput
{
    private readonly Dictionary<string, string> _parts = [];
    private bool _stopped;
    private bool _error;
    private string _finishShape = "missing";

    internal void Accept(string line)
    {
        if (line.Length > 65536) throw new InvalidDataException("Engine event exceeds its bound.");
        if (JsonNode.Parse(line) is not JsonObject record || record["type"] is not JsonValue kind
            || !kind.TryGetValue<string>(out var type)) throw new InvalidDataException("Engine event is malformed.");
        if (type == "step_start") { _parts.Clear(); _stopped = false; }
        if (type == "tool_use") _parts.Clear();
        if (type == "error") _error = true;
        if (type == "step_finish")
        {
            var raw = record["part"]?["reason"];
            _finishShape = raw is JsonObject shape ? "object:" + string.Join(',', shape.Select(p => p.Key).Where(k => k.Length < 32 && k.All(char.IsAsciiLetter)).Take(8))
                : raw is JsonValue scalar && scalar.TryGetValue<string>(out var label)
                    ? label is "stop" or "length" or "tool-calls" or "unknown" ? "string:" + label : "string:other" : "absent";
            _stopped = record["part"]?["reason"] is JsonValue reason && reason.TryGetValue<string>(out var value) && value == "stop";
        }
        if (type != "text") return;
        if (record["part"] is not JsonObject part || part["text"] is not JsonValue text || !text.TryGetValue<string>(out var content))
            throw new InvalidDataException("Engine text is malformed.");
        var id = part["id"] is JsonValue identifier && identifier.TryGetValue<string>(out var existing) ? existing : _parts.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _parts[id] = content;
        if (_parts.Count > 64 || _parts.Values.Sum(p => (long)p.Length) > NodeExecutionProtocol.MaximumInterpretationCharacters)
            throw new InvalidDataException("Engine result exceeds its bound.");
    }

    internal LocalEngineResult Finish(int exitCode, bool? accountedStop = null)
    {
        var text = string.Join("\n", _parts.Values);
        var terminal = accountedStop ?? _stopped;
        return exitCode == 0 && !_error && terminal && !string.IsNullOrWhiteSpace(text)
            && text.Length <= NodeExecutionProtocol.MaximumInterpretationCharacters ? new(true, text)
            : new(false, null, exitCode != 0 ? "engine_exit" : _error ? "engine_error" : !terminal ? "engine_incomplete" : "engine_empty", exitCode, _finishShape);
    }
}
