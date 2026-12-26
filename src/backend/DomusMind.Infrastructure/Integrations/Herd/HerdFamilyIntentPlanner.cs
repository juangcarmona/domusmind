using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Herd;

internal sealed class HerdFamilyIntentPlanner(IHttpClientFactory clients, IOptions<HerdFamilyIntentOptions> options,
    TimeProvider time) : ITelegramFamilyActionPlanner
{
    internal const string Protocol = "herd-family-intent/0.1";
    internal const string ShoppingProtocol = "herd-family-intent/0.2";
    internal const int MaxResponseBytes = 16 * 1024;
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNameCaseInsensitive = false,
        AllowDuplicateProperties = false,
    };

    public async Task<TelegramFamilyIntent> PlanAsync(TelegramFamilyActionInput input, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var endpoint = options.Value.GetEndpoint();
        if (endpoint is null || input.TurnId == Guid.Empty || input.HouseholdId == Guid.Empty || input.PairingId == Guid.Empty
            || !TelegramFamilyIntentParser.BoundedText(input.Text, 2048) || input.Locale != "es"
            || input.AllowedIntents.Count is < 1 or > 4
            || input.AllowedIntents.Distinct(StringComparer.Ordinal).Count() != input.AllowedIntents.Count
            || input.AllowedIntents.Any(kind => kind is not ("shopping.create" or "shopping.add" or "shopping.purchase" or "agenda.create")))
            return new TelegramFamilyIntent.Unavailable();

        var issued = DateTimeOffset.FromUnixTimeSeconds(time.GetUtcNow().ToUnixTimeSeconds()).UtcDateTime;
        var shopping = input.AllowedIntents.Any(kind => kind is "shopping.add" or "shopping.purchase");
        var protocol = shopping ? ShoppingProtocol : Protocol;
        var body = new PlanRequest(protocol, input.TurnId, issued, issued.AddSeconds(45), input.HouseholdId,
            new("telegram-group", input.PairingId), input.Text, input.Locale, input.HouseholdDate, input.AllowedIntents, shopping ? input.HasCurrentShoppingList : null);
        try
        {
            using var client = clients.CreateClient(HerdFamilyIntentOptions.SectionName);
            using var content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(body, Wire));
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
            using var response = await client.PostAsync(endpoint, content, ct);
            if (response.StatusCode != HttpStatusCode.OK ||
                !string.Equals(response.Content.Headers.ContentType?.MediaType, "application/json", StringComparison.OrdinalIgnoreCase))
                return new TelegramFamilyIntent.Unavailable();
            var bytes = await response.Content.ReadAsByteArrayAsync(ct);
            return bytes.Length > MaxResponseBytes ? new TelegramFamilyIntent.Unavailable()
                : Resolve(input, protocol, JsonSerializer.Deserialize<PlanReply>(bytes, Wire));
        }
        catch (Exception error) when (error is HttpRequestException or IOException or InvalidDataException or CryptographicException
            or UnauthorizedAccessException or JsonException || error is OperationCanceledException && !ct.IsCancellationRequested)
        {
            return new TelegramFamilyIntent.Unavailable();
        }
    }

    private static TelegramFamilyIntent Resolve(TelegramFamilyActionInput input, string protocol, PlanReply? reply)
    {
        if (reply is null || reply.Protocol != protocol || reply.TurnId != input.TurnId)
            return new TelegramFamilyIntent.Unavailable();
        if (reply.Status == "unsupported" && reply is { Proposal: null, Clarification: null, Code: null })
            return new TelegramFamilyIntent.Unsupported();
        if (reply.Status == "clarify" && reply is { Proposal: null, Clarification: { } clarification, Code: null })
        {
            if (clarification is { Reason: "ambiguous_time", Choices.Length: 2 } &&
                TelegramFamilyIntentParser.Clock(clarification.Choices[0], out var first) && TelegramFamilyIntentParser.Clock(clarification.Choices[1], out var second) && first < second)
                return new TelegramFamilyIntent.ClarifyTime(first, second);
            if (clarification.Choices is null or { Length: 0 } &&
                clarification.Reason is "ambiguous_time" or "missing_day" or "missing_subject" or "ambiguous_request" or "missing_list" or "missing_items")
                return new TelegramFamilyIntent.Clarify(clarification.Reason);
        }
        if (reply.Status == "proposed" && reply is { Proposal: { } proposal, Clarification: null, Code: null }
            && input.AllowedIntents.Contains(proposal.Kind, StringComparer.Ordinal) &&
            proposal.Arguments.ValueKind == JsonValueKind.Object)
        {
            return TelegramFamilyIntentParser.ReadProposal(proposal.Kind, proposal.Arguments, input.HasCurrentShoppingList)
                ?? new TelegramFamilyIntent.Unavailable();
        }
        return new TelegramFamilyIntent.Unavailable();
    }

    internal static TelegramFamilyIntent? ReadProposal(string kind, JsonElement arguments, bool hasCurrentShoppingList, bool owl = false)
        => TelegramFamilyIntentParser.ReadProposal(kind, arguments, hasCurrentShoppingList, owl);

    /* parser extracted to neutral Telegram integration namespace */
    private sealed record PlanRequest(string Protocol, Guid TurnId, DateTime IssuedAtUtc, DateTime ExpiresAtUtc,
        Guid HouseholdId, Audience Audience, string Text, string Locale, DateOnly? HouseholdDate, IReadOnlyList<string> AllowedIntents,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? HasCurrentShoppingList);
    private sealed record Audience(string Kind, Guid Id);
    private sealed record PlanReply(string Protocol, Guid TurnId, string Status, Proposal? Proposal, Clarification? Clarification, string? Code);
    private sealed record Proposal(string Kind, JsonElement Arguments);
    private sealed record Clarification(string Reason, string[]? Choices);
}
