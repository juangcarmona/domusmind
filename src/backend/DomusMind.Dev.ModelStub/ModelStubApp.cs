using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DomusMind.Dev.ModelStub;

/// <summary>
/// Development model endpoint (ADR-0028): answers like an OpenAI-compatible server without any model. The answer is
/// deterministic, always carries the prefix <c>STUB: </c> and never repeats the request text. The configured key
/// (<c>Stub:ApiKey</c>) is required. It is not a product component and ships nowhere.
/// </summary>
public static class ModelStubApp
{
    public const string ModelId = "dev-stub-1";
    public const string Prefix = "STUB: ";

    public static WebApplication Create(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);
        var app = builder.Build();
        var apiKey = app.Configuration["Stub:ApiKey"] ?? string.Empty;

        app.MapGet("/health", () => Results.Ok("Healthy"));
        app.MapPost("/v1/chat/completions", (HttpRequest request, JsonObject body) =>
            IsAuthorized(request, apiKey) ? Results.Json(Answer(body)) : Results.Unauthorized());
        return app;
    }

    private static bool IsAuthorized(HttpRequest request, string apiKey)
    {
        const string bearer = "Bearer ";
        var header = request.Headers.Authorization.ToString();
        if (apiKey.Length == 0 || !header.StartsWith(bearer, StringComparison.Ordinal)) return false;
        return CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(header[bearer.Length..])),
            SHA256.HashData(Encoding.UTF8.GetBytes(apiKey)));
    }

    private static object Answer(JsonObject body)
    {
        var length = LastUserMessageLength(body);
        var promptTokens = Math.Max(1, TotalLength(body) / 4);
        var content = $"{Prefix}this is a development stub, not a model. It received a message of {length} characters.";
        return new
        {
            id = "chatcmpl-dev-stub",
            @object = "chat.completion",
            created = 0,
            model = ModelId,
            choices = new[] { new { index = 0, message = new { role = "assistant", content }, finish_reason = "stop" } },
            usage = new { prompt_tokens = promptTokens, completion_tokens = content.Length / 4, total_tokens = promptTokens + content.Length / 4 },
        };
    }

    private static int LastUserMessageLength(JsonObject body) =>
        body["messages"] is JsonArray messages
            ? messages.OfType<JsonObject>().Where(m => m["role"]?.GetValue<string>() == "user").Select(ContentLength).LastOrDefault()
            : 0;

    private static int TotalLength(JsonObject body) =>
        body["messages"] is JsonArray messages ? messages.OfType<JsonObject>().Sum(ContentLength) : 0;

    private static int ContentLength(JsonObject message) =>
        message["content"] is JsonValue value && value.TryGetValue<string>(out var text) ? text.Length : 0;
}
