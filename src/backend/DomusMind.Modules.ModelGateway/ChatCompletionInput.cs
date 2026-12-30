using System.Text.Json.Nodes;

namespace DomusMind.Modules.ModelGateway;

internal static class ChatCompletionInput
{
    internal static string[] Errors(JsonObject body)
    {
        var errors = new List<string>();
        if (body["model"] is not JsonValue model || !model.TryGetValue<string>(out var name) || string.IsNullOrWhiteSpace(name))
            errors.Add("chat.model_required");
        if (body["messages"] is not JsonArray { Count: > 0 }) errors.Add("chat.messages_required");
        if (body["stream"] is JsonValue stream && stream.TryGetValue<bool>(out var streaming) && streaming)
            errors.Add("chat.stream_not_supported");
        return [.. errors];
    }
}
