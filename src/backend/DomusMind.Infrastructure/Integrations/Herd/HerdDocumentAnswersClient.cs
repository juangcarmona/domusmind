using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Application.Abstractions.Integrations.Herd;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Herd;

internal sealed class HerdDocumentAnswersClient(IHttpClientFactory clients, IOptions<HerdDocumentAnswersOptions> options,
    TimeProvider time, ILogger<HerdDocumentAnswersClient> logger) : IHerdDocumentAnswersClient
{
    internal const string HttpClientName = "HerdDocumentAnswers";
    public bool PersonalQuestionsEnabled => options.Value.PersonalQuestionsEnabled;
    internal const int MaxResponseBytes = 16 * 1024;
    private const int MaxRequestBytes = 96 * 1024;
    private const string Protocol = "herd-documents/1";
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNameCaseInsensitive = false,
    };

    public async Task<HerdDocumentAnswer?> AnswerAsync(HerdDocumentAnswerInput input, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var endpoint = options.Value.GetEndpoint();
        if (endpoint is null || !ValidInput(input) ||
            input.AudienceKind == HerdDocumentAudienceKind.Personal && !PersonalQuestionsEnabled) return null;

        var now = DateTimeOffset.FromUnixTimeSeconds(time.GetUtcNow().ToUnixTimeSeconds()).UtcDateTime;
        var request = new DocumentAnswerRequest(Protocol, Guid.NewGuid(), now, now.AddSeconds(60),
            input.HouseholdId, new(input.AudienceKind == HerdDocumentAudienceKind.TelegramGroup ? "telegram-group" : "personal",
                input.AudienceId.ToString("D")), input.Question, input.Locale, input.Evidence);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(request, Wire);
        if (bytes.Length > MaxRequestBytes) return null;

        try
        {
            using var client = clients.CreateClient(HttpClientName);
            using var data = new ByteArrayContent(bytes);
            data.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
            using var response = await client.PostAsync(endpoint, data, ct);
            if (response.StatusCode != HttpStatusCode.OK ||
                !string.Equals(response.Content.Headers.ContentType?.MediaType, "application/json", StringComparison.OrdinalIgnoreCase))
                return null;

            var body = await response.Content.ReadAsByteArrayAsync(ct);
            if (body.Length > MaxResponseBytes) return null;

            var answer = JsonSerializer.Deserialize<DocumentAnswerReply>(body, Wire);
            return answer is not null && Matches(request, answer)
                ? new(answer.Status, answer.Quotes, answer.Model, answer.ExecutionId)
                : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or JsonException
            or UnauthorizedAccessException or CryptographicException || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogDebug("Herd document request {RequestId} is unavailable", request.RequestId);
            return null;
        }
    }

    private static bool ValidInput(HerdDocumentAnswerInput input) =>
        input.HouseholdId != Guid.Empty && input.AudienceId != Guid.Empty &&
        input.AudienceKind is HerdDocumentAudienceKind.Personal or HerdDocumentAudienceKind.TelegramGroup &&
        ValidText(input.Question, HerdDocumentAnswerLimits.QuestionBytes) &&
        ValidText(input.Locale, 16) && input.Locale.All(character => char.IsAsciiLetterOrDigit(character) || character == '-') &&
        input.Evidence is { Count: > 0 and <= HerdDocumentAnswerLimits.EvidenceCount } &&
        input.Evidence.All(item => item is not null && ValidIdentifier(item.Id) &&
            ValidText(item.Text, HerdDocumentAnswerLimits.EvidenceBytes)) &&
        input.Evidence.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() == input.Evidence.Count &&
        input.Evidence.Sum(item => Encoding.UTF8.GetByteCount(item.Text)) <= HerdDocumentAnswerLimits.EvidenceBytes;

    private static bool Matches(DocumentAnswerRequest request, DocumentAnswerReply answer)
    {
        if (answer.Protocol != Protocol || answer.RequestId != request.RequestId ||
            !Guid.TryParseExact(answer.ExecutionId, "N", out var executionId) || executionId == Guid.Empty ||
            !ValidText(answer.Model, 200) || answer.Model.Any(char.IsControl))
            return false;

        if (answer is { Status: "insufficient_evidence", Quotes.Count: 0 }) return true;
        if (answer is not { Status: "answered", Quotes.Count: > 0 and <= HerdDocumentAnswerLimits.QuoteCount } ||
            answer.Quotes.Distinct().Count() != answer.Quotes.Count)
            return false;

        var evidence = request.Evidence.ToDictionary(item => item.Id, item => item.Text, StringComparer.Ordinal);
        return answer.Quotes.All(quote => quote is not null && ValidIdentifier(quote.EvidenceId) &&
            evidence.TryGetValue(quote.EvidenceId, out var text) &&
            ValidText(quote.Text, HerdDocumentAnswerLimits.QuoteBytes) && text.Contains(quote.Text, StringComparison.Ordinal));
    }

    private static bool ValidIdentifier(string? value) => value is { Length: > 0 and <= 64 } &&
        value.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-' or ':');

    private static bool ValidText(string? value, int bytes) => !string.IsNullOrWhiteSpace(value) && Encoding.UTF8.GetByteCount(value) <= bytes;

    private sealed record DocumentAnswerRequest(string Protocol, Guid RequestId, DateTime IssuedAtUtc, DateTime ExpiresAtUtc,
        Guid HouseholdId, DocumentAudience Audience, string Question, string Locale, IReadOnlyList<HerdDocumentEvidence> Evidence);
    private sealed record DocumentAudience(string Kind, string Id);
    private sealed record DocumentAnswerReply(string Protocol, Guid RequestId, string Status, IReadOnlyList<HerdDocumentQuote> Quotes,
        string Model, string ExecutionId);
}
