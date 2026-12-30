using System.Text;
using System.Text.Json.Nodes;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

internal static class ChatCompletionSse
{
    internal static bool IsTerminalText(string body) => JsonNode.Parse(body) is JsonObject completion
        && completion["choices"] is JsonArray { Count: 1 } choices && choices[0] is JsonObject choice
        && choice["finish_reason"] is JsonValue reason && reason.TryGetValue<string>(out var finish) && finish == "stop"
        && choice["message"] is JsonObject message && message["content"] is JsonValue text
        && text.TryGetValue<string>(out var content) && !string.IsNullOrWhiteSpace(content)
        && (message["tool_calls"] is null || message["tool_calls"] is JsonArray { Count: 0 });

    internal static string Encode(string body)
    {
        if (body.Length > 131072 || JsonNode.Parse(body) is not JsonObject completion
            || completion["choices"] is not JsonArray { Count: 1 } choices
            || choices[0] is not JsonObject choice || choice["message"] is not JsonObject message)
            throw new InvalidDataException("Model completion shape is unsupported.");
        var delta = new JsonObject { ["role"] = "assistant", ["content"] = message["content"]?.DeepClone() };
        if (message["tool_calls"] is JsonArray tools)
            delta["tool_calls"] = new JsonArray(tools.Select((tool, index) =>
            {
                var call = tool?.DeepClone() as JsonObject ?? throw new InvalidDataException("Model tool call is malformed.");
                call["index"] = index;
                return (JsonNode)call;
            }).ToArray());
        var output = new StringBuilder();
        Frame(new JsonArray(new JsonObject { ["index"] = 0, ["delta"] = delta, ["finish_reason"] = null }));
        Frame(new JsonArray(new JsonObject { ["index"] = 0, ["delta"] = new JsonObject(), ["finish_reason"] = choice["finish_reason"]?.DeepClone() }));
        if (completion["usage"] is { } usage) Frame(new JsonArray(), usage);
        output.Append("data: [DONE]\n\n");
        return output.ToString();

        void Frame(JsonArray frameChoices, JsonNode? usage = null)
        {
            var frame = new JsonObject
            {
                ["id"] = completion["id"]?.DeepClone(), ["object"] = "chat.completion.chunk", ["created"] = completion["created"]?.DeepClone(),
                ["model"] = NodeExecutionProtocol.ModelAlias, ["choices"] = frameChoices
            };
            if (usage is not null) frame["usage"] = usage.DeepClone();
            output.Append("data: ").Append(frame.ToJsonString()).Append("\n\n");
        }
    }
}
