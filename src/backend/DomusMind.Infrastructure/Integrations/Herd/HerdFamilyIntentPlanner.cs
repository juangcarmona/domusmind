using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Herd;

internal sealed class HerdFamilyIntentPlanner(IHttpClientFactory clients, IOptions<HerdFamilyIntentOptions> options,
    TimeProvider time) : ITelegramFamilyActionPlanner
{
    internal const string Protocol = "herd-family-intent/0.1";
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
            || !BoundedText(input.Text, 2048) || input.Locale != "es"
            || input.AllowedIntents.Count is < 1 or > 2
            || input.AllowedIntents.Distinct(StringComparer.Ordinal).Count() != input.AllowedIntents.Count
            || input.AllowedIntents.Any(kind => kind is not ("shopping.create" or "agenda.create")))
            return new TelegramFamilyIntent.Unavailable();

        var issued = DateTimeOffset.FromUnixTimeSeconds(time.GetUtcNow().ToUnixTimeSeconds()).UtcDateTime;
        var body = new PlanRequest(Protocol, input.TurnId, issued, issued.AddSeconds(45), input.HouseholdId,
            new("telegram-group", input.PairingId), input.Text, input.Locale, input.HouseholdDate, input.AllowedIntents);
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
                : Resolve(input, JsonSerializer.Deserialize<PlanReply>(bytes, Wire));
        }
        catch (Exception error) when (error is HttpRequestException or IOException or InvalidDataException or CryptographicException
            or UnauthorizedAccessException or JsonException || error is OperationCanceledException && !ct.IsCancellationRequested)
        {
            return new TelegramFamilyIntent.Unavailable();
        }
    }

    private static TelegramFamilyIntent Resolve(TelegramFamilyActionInput input, PlanReply? reply)
    {
        if (reply is null || reply.Protocol != Protocol || reply.TurnId != input.TurnId)
            return new TelegramFamilyIntent.Unavailable();
        if (reply.Status == "unsupported" && reply is { Proposal: null, Clarification: null, Code: null })
            return new TelegramFamilyIntent.Unsupported();
        if (reply.Status == "clarify" && reply is { Proposal: null, Clarification: { } clarification, Code: null })
        {
            if (clarification is { Reason: "ambiguous_time", Choices.Length: 2 } &&
                Clock(clarification.Choices[0], out var first) && Clock(clarification.Choices[1], out var second) && first < second)
                return new TelegramFamilyIntent.ClarifyTime(first, second);
            if (clarification.Choices is null or { Length: 0 } &&
                clarification.Reason is "ambiguous_time" or "missing_day" or "missing_subject" or "ambiguous_request")
                return new TelegramFamilyIntent.Clarify(clarification.Reason);
        }
        if (reply.Status == "proposed" && reply is { Proposal: { } proposal, Clarification: null, Code: null }
            && input.AllowedIntents.Contains(proposal.Kind, StringComparer.Ordinal) &&
            proposal.Arguments.ValueKind == JsonValueKind.Object)
        {
            if (proposal.Kind == "shopping.create" && proposal.Arguments.Deserialize<ShoppingArguments>(Wire) is { } shopping
                && BoundedText(shopping.Name, 400))
                return new TelegramFamilyIntent.CreateShoppingList(shopping.Name);
            if (proposal.Kind == "agenda.create" && proposal.Arguments.Deserialize<AgendaArguments>(Wire) is { } agenda
                && BoundedText(agenda.Title, 800) && agenda.Date != default && Clock(agenda.Time, out var clock))
                return new TelegramFamilyIntent.CreateSelfAgendaEvent(agenda.Title, agenda.Date, clock);
        }
        return new TelegramFamilyIntent.Unavailable();
    }

    private static bool Clock(string? value, out TimeOnly time) =>
        TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    private static bool BoundedText(string? value, int bytes) => !string.IsNullOrWhiteSpace(value)
        && Encoding.UTF8.GetByteCount(value) <= bytes && !value.Any(char.IsControl);

    private sealed record PlanRequest(string Protocol, Guid TurnId, DateTime IssuedAtUtc, DateTime ExpiresAtUtc,
        Guid HouseholdId, Audience Audience, string Text, string Locale, DateOnly? HouseholdDate, IReadOnlyList<string> AllowedIntents);
    private sealed record Audience(string Kind, Guid Id);
    private sealed record PlanReply(string Protocol, Guid TurnId, string Status, Proposal? Proposal, Clarification? Clarification, string? Code);
    private sealed record Proposal(string Kind, JsonElement Arguments);
    private sealed record Clarification(string Reason, string[]? Choices);
    private sealed record AgendaArguments(string Title, DateOnly Date, string Time);
    private sealed record ShoppingArguments(string Name);
}
