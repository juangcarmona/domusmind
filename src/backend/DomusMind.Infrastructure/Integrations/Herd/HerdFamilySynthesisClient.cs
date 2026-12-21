using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Application.Abstractions.Integrations.Herd;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Herd;

internal sealed class HerdFamilySynthesisClient(IHttpClientFactory clients, IOptions<HerdFamilySynthesisOptions> options,
    TimeProvider time, ILogger<HerdFamilySynthesisClient> logger) : IHerdFamilySynthesisClient
{
    internal const string HttpClientName = "HerdFamilySynthesis";
    private const string Protocol = "herd-family/1";
    private const int RequestBytes = 16 * 1024;
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task<HerdFamilySynthesisResult?> SynthesizeAsync(HerdFamilySynthesisInput input,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var endpoint = options.Value.GetEndpoint();
        if (endpoint is null || !TryBuildRequest(input, time.GetUtcNow(), out var request)) return null;

        var bytes = JsonSerializer.SerializeToUtf8Bytes(request, Wire);
        if (bytes.Length > RequestBytes) return null;

        try
        {
            using var content = new ByteArrayContent(bytes);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
            using var client = clients.CreateClient(HttpClientName);
            using var response = await client.PostAsync(endpoint, content, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogDebug("Herd family request {RequestId} returned {StatusCode}", request.RequestId,
                    (int)response.StatusCode);
                return null;
            }

            if (!string.Equals(response.Content.Headers.ContentType?.MediaType, "application/json",
                StringComparison.OrdinalIgnoreCase)) return null;
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            var result = await JsonSerializer.DeserializeAsync<HerdFamilySynthesisResult>(stream, Wire, ct);
            if (result is not null && Matches(request, result)) return result;

            logger.LogDebug("Herd family request {RequestId} returned an invalid result", request.RequestId);
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or JsonException or UnauthorizedAccessException
            or CryptographicException || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogDebug("Herd family request {RequestId} is unavailable", request.RequestId);
            return null;
        }
    }

    private static bool TryBuildRequest(HerdFamilySynthesisInput input, DateTimeOffset now,
        out SynthesisRequest request)
    {
        request = null!;
        if (input.HouseholdId == Guid.Empty || input.AudienceId == Guid.Empty || input.RequestId == Guid.Empty ||
            input.Rows is not { Count: >= 1 and <= 20 } || !ValidLine(input.Question, 320))
            return false;

        var agenda = input.Operation == HerdFamilyOperation.Agenda;
        if (agenda ? input.Date is null || !TimeZoneInfo.TryFindSystemTimeZoneById(input.TimeZone ?? "", out var zone) ||
                     !zone.HasIanaId
                   : input.Operation != HerdFamilyOperation.Lists || input.Date is not null || input.TimeZone is not null)
            return false;

        if (input.Rows.Any(row => row is null || !ValidLine(row.Title, 200) ||
            (agenda ? row.Parent is not null || row.Checked is not null || row.Time?.Ticks % TimeSpan.TicksPerMinute > 0
                    : row.Time is not null || row.Parent is not null && !ValidLine(row.Parent, 200))))
            return false;

        var rows = input.Rows.Select(row => new SynthesisRow(row.Title,
            row.Time?.ToString("HH:mm", CultureInfo.InvariantCulture), row.Parent, row.Checked)).ToArray();
        request = new(Protocol, input.RequestId ?? Guid.NewGuid(), now.ToUniversalTime(), input.HouseholdId, input.AudienceId,
            agenda ? "agenda" : "lists", input.Incomplete ? "incomplete" : "ok", input.Question, rows, input.Date, input.TimeZone);
        return true;
    }

    private static bool Matches(SynthesisRequest request, HerdFamilySynthesisResult result)
    {
        if (result.Protocol != Protocol || result.RequestId != request.RequestId || result.Producer != "Herd · Shepherd" ||
            result.Source != "DomusMind" || !Guid.TryParseExact(result.ExecutionId, "N", out var executionId) ||
            executionId == Guid.Empty || !ValidLine(result.Model, 200) ||
            result.Text is not { Length: > 0 and <= RequestBytes } ||
            (request.Status == "incomplete" ? result.Status != "incomplete" : result.Status is not ("ok" or "no-match")))
            return false;

        // Verify the exact text that the current versioned Herd formatter can derive. The
        // certified service cannot add rows, mutate a supplied value or repeat a row.
        return HerdFamilySelectionText.Matches(request.Operation, request.Date, request.TimeZone,
            request.Rows.Select(FormatRow).ToList(), result);
    }

    private static string FormatRow(SynthesisRow row) =>
        "• " + (row.Time is null ? "" : row.Time + " · ") + (row.Parent is null ? "" : row.Parent + ": ") +
        (row.Checked is { } done ? done ? "[✓] " : "[ ] " : "") + row.Title;

    private static bool ValidLine(string? value, int limit) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= limit &&
        !value.Any(character => char.IsControl(character) || character is '\u2028' or '\u2029');

    private sealed record SynthesisRequest(string Protocol, Guid RequestId, DateTimeOffset IssuedAt,
        Guid HouseholdId, Guid AudienceId, string Operation, string Status, string Question,
        SynthesisRow[] Rows, DateOnly? Date, string? TimeZone);

    private sealed record SynthesisRow(string Title, string? Time, string? Parent, bool? Checked);
}
