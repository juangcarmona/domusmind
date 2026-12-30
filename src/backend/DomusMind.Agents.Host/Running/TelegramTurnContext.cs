using System.Text.Json;
using System.Text.Json.Nodes;
using DomusMind.Agents.Contracts;
using Microsoft.Extensions.AI;

namespace DomusMind.Agents.Host.Running;

internal static class TelegramTurnContext
{
    internal sealed record Input(string Data, long PromptTokens = 0, long OutputTokens = 0);

    private const string ChooseContext = """
        Clasifica de dónde sale la referencia que necesita el mensaje actual. Si pide apuntar, cambiar u operar sobre
        algo sin identificar y no hay una propuesta abierta que lo identifique, elige group. Si modifica la propuesta
        abierta, elige exchange. Si el mensaje es autosuficiente, elige current. Solo devuelve el objeto JSON.
        """;

    private static readonly ChatResponseFormat Format = ChatResponseFormat.ForJsonSchema(JsonSerializer.Deserialize<JsonElement>("""
        {
          "type": "object",
          "properties": { "source": { "type": "string", "enum": ["current", "exchange", "group"] } },
          "required": ["source"],
          "additionalProperties": false
        }
        """), "telegram_context");

    public static async Task<Input> ResolveAsync(string original, JsonElement turn, IChatClient chat,
        IReadOnlyList<AIFunction> tools, CancellationToken ct)
    {
        if (!turn.TryGetProperty("groupMessagesSinceExchange", out var newer) || newer.ValueKind != JsonValueKind.True
            || !turn.TryGetProperty("recentExchange", out var history) || history.ValueKind != JsonValueKind.Array
            || tools.FirstOrDefault(tool => tool.Name == TelegramToolNames.ReadRecentMessages) is not { } read)
            return new(original);

        var exchanges = history.EnumerateArray().ToArray();
        if (exchanges.Any(exchange => exchange.GetProperty("RepliedTo").GetBoolean())) return new(original);

        var choice = JsonSerializer.Serialize(new
        {
            text = turn.GetProperty("text"),
            openOffers = exchanges.Where(exchange => exchange.GetProperty("OfferState").GetString() == "open").ToArray(),
        });
        var response = await chat.GetResponseAsync(
            [new ChatMessage(ChatRole.System, ChooseContext), new ChatMessage(ChatRole.User, choice)],
            new ChatOptions { Temperature = 0, MaxOutputTokens = 96, ResponseFormat = Format }, ct);
        var input = new Input(original, response.Usage?.InputTokenCount ?? 0, response.Usage?.OutputTokenCount ?? 0);
        try
        {
            using var answer = JsonDocument.Parse(response.Text ?? "");
            if (answer.RootElement.ValueKind != JsonValueKind.Object
                || !answer.RootElement.TryGetProperty("source", out var source)
                || source.ValueKind != JsonValueKind.String || source.GetString() != "group") return input;

            var result = await read.InvokeAsync(new AIFunctionArguments { ["reference"] = "other", ["limit"] = 12 }, ct);
            if (JsonNode.Parse(result?.ToString() ?? "") is not JsonObject window
                || window["recentMessages"] is not JsonArray group) return input;
            var payload = JsonNode.Parse(original)!.AsObject();
            payload["recentGroupMessages"] = group.DeepClone();
            return input with { Data = payload.ToJsonString() };
        }
        catch (JsonException)
        {
            // A malformed decision or a tool refusal carries no authority to open additional context.
            return input;
        }
    }
}
