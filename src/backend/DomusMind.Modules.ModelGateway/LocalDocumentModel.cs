using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DomusMind.Modules.ModelGateway.Contracts;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.ModelGateway;

internal sealed class LocalDocumentModel(EndpointSelection selection, UpstreamModelClient upstream,
    IOptions<ModelGatewayOptions> options) : ILocalDocumentModel
{
    public bool IsConfigured => selection.Select(options.Value.ChatModel) is { Kind: EndpointKind.Local };

    public async Task<LocalDocumentCompletion?> CompleteAsync(string instruction, string data, IReadOnlyList<string> pngPages,
        CancellationToken cancellationToken)
    {
        var model = options.Value.ChatModel;
        if (selection.Select(model) is not { Kind: EndpointKind.Local } endpoint ||
            string.IsNullOrEmpty(instruction) || Encoding.UTF8.GetByteCount(data) > 64 * 1024 ||
            pngPages.Count > 8 || pngPages.Sum(page => (long)page.Length) > 6 * 1024 * 1024)
            return null;

        var content = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = data });
        foreach (var page in pngPages)
            content.Add(new JsonObject
            {
                ["type"] = "image_url",
                ["image_url"] = new JsonObject { ["url"] = $"data:image/png;base64,{page}" },
            });

        var request = new JsonObject
        {
            ["model"] = model,
            ["messages"] = new JsonArray(
                new JsonObject { ["role"] = "system", ["content"] = instruction },
                new JsonObject { ["role"] = "user", ["content"] = content }),
            ["response_format"] = new JsonObject { ["type"] = "json_object" },
            ["temperature"] = 0,
            ["max_tokens"] = 900,
        };
        var result = await upstream.CompleteAsync(endpoint, request, cancellationToken);
        if (result.Outcome != UpstreamOutcome.Answered || result.Body is null) return null;
        try
        {
            if (JsonNode.Parse(result.Body)?["choices"] is JsonArray { Count: 1 } choices
                && choices[0]?["message"]?["content"] is JsonValue contentValue
                && contentValue.TryGetValue<string>(out var json)
                && json is { Length: > 0 and <= 12_000 })
                return new(json, model);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException) { }
        return null;
    }
}
