using System.Net;
using System.Text.Json;
using DomusMind.Application.Features.Chats.Assistant;
using DomusMind.Infrastructure.Chats;

namespace DomusMind.Infrastructure.Tests.Chats;

public sealed class AssistantStructuredRequestTests
{
    [Fact]
    public async Task ActualOutgoingRequestIsAcceptedByStrictSchemaProviderWithNullableCompleteProposal()
    {
        using var provider = new StrictProvider();
        using var http = new HttpClient(provider);
        var adapter = new OpenAiCompatibleChatAssistant(new Factory(http));
        var result = await adapter.CompleteAsync(new(Guid.NewGuid(), "Synthetic provider", "Hosted",
            "OpenAICompatible", "https://fixture.invalid/v1/chat/completions", "synthetic-model", null),
            new("Pregunta sintética", [], "No household data", false), default);
        Assert.Null(provider.Rejection);
        Assert.Equal("Respuesta sintética", result.Answer); Assert.Null(result.Proposal);
        var wire = provider.Request!.Value;
        Assert.Equal("synthetic-model", wire.GetProperty("model").GetString());
        var format = wire.GetProperty("response_format");
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        Assert.True(format.GetProperty("json_schema").GetProperty("strict").GetBoolean());
        var schema = format.GetProperty("json_schema").GetProperty("schema");
        Assert.Equal(new[] { "answer", "proposal" }, schema.GetProperty("required").EnumerateArray().Select(x => x.GetString()));
        Assert.False(schema.GetProperty("additionalProperties").GetBoolean());
        var variants = schema.GetProperty("properties").GetProperty("proposal").GetProperty("anyOf");
        Assert.Contains(variants.EnumerateArray(), x => x.GetProperty("type").GetString() == "null");
        var proposal = variants.EnumerateArray().Single(x => x.GetProperty("type").GetString() == "object");
        Assert.Equal(12, proposal.GetProperty("required").GetArrayLength());
        Assert.False(proposal.GetProperty("additionalProperties").GetBoolean());
        foreach (var name in new[] { "targetId", "itemId", "title", "description", "date", "time", "endDate", "endTime", "quantity", "note", "unresolvedDetails" })
            Assert.Contains(proposal.GetProperty("properties").GetProperty(name).GetProperty("type").EnumerateArray(),
                x => x.GetString() == "null");
    }

    private sealed class Factory(HttpClient http) : IHttpClientFactory
    { public HttpClient CreateClient(string name) => http; }
    private sealed class StrictProvider : HttpMessageHandler
    {
        public JsonElement? Request { get; private set; }
        public string? Rejection { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            Request = json.RootElement.Clone();
            try
            {
                ValidateNode(Request.Value.GetProperty("response_format").GetProperty("json_schema").GetProperty("schema"));
                return new(HttpStatusCode.OK) { Content = new StringContent("""
                    {"choices":[{"message":{"content":"{\"answer\":\"Respuesta sintética\",\"proposal\":null}"}}]}
                    """) };
            }
            catch (InvalidOperationException error)
            {
                Rejection = error.Message;
                return new(HttpStatusCode.BadRequest) { Content = new StringContent("invalid_response_format: invalid JSON Schema") };
            }
        }
        // JSON Schema nodes must be objects or booleans. Strict objects require every declared field,
        // and no undeclared fields; recursively validate actual property schemas and union branches.
        private static void ValidateNode(JsonElement node)
        {
            if (node.ValueKind is JsonValueKind.True or JsonValueKind.False) return;
            if (node.ValueKind != JsonValueKind.Object) throw new InvalidOperationException("Schema node must be object or boolean.");
            if (node.TryGetProperty("properties", out var properties))
            {
                if (properties.ValueKind != JsonValueKind.Object) throw new InvalidOperationException("Invalid properties map.");
                var names = properties.EnumerateObject().Select(x => x.Name).Order().ToArray();
                foreach (var property in properties.EnumerateObject()) ValidateNode(property.Value);
                if (!node.TryGetProperty("required", out var required) || required.ValueKind != JsonValueKind.Array
                    || required.EnumerateArray().Any(x => x.ValueKind != JsonValueKind.String)
                    || !names.SequenceEqual(required.EnumerateArray().Select(x => x.GetString()!).Order())
                    || !node.TryGetProperty("additionalProperties", out var extra) || extra.ValueKind != JsonValueKind.False)
                    throw new InvalidOperationException("Strict object must require all properties and forbid extras.");
            }
            foreach (var union in new[] { "anyOf", "oneOf", "allOf" })
                if (node.TryGetProperty(union, out var variants))
                {
                    if (variants.ValueKind != JsonValueKind.Array) throw new InvalidOperationException("Invalid schema union.");
                    foreach (var variant in variants.EnumerateArray()) ValidateNode(variant);
                }
            if (node.TryGetProperty("items", out var items)) ValidateNode(items);
        }
    }
}
