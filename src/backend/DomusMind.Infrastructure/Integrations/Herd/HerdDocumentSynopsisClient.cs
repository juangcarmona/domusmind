using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Application.Features.Documents;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Herd;

public sealed class HerdDocumentSynopsisOptions
{
    public bool Enabled { get; set; }
    public string Endpoint { get; set; } = "";
    public string TrustCertificateFile { get; set; } = "";
    public string ClientCertificateFile { get; set; } = "";
    public string ClientPrivateKeyFile { get; set; } = "";
}

internal sealed class HerdDocumentSynopsisClient(IHttpClientFactory clients, IOptions<HerdDocumentSynopsisOptions> options,
    TimeProvider time) : IDocumentSynopsisGenerator
{
    internal const string HttpClientName = "HerdDocumentSynopsis";
    internal const string Route = "/family/v1/document-synopsis";
    private const string Protocol = "herd-document-synopsis/1";
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
        { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, PropertyNameCaseInsensitive = false };

    public async Task<GeneratedDocumentSynopsis?> GenerateAsync(Guid familyId, Guid documentId, Guid fileId,
        DocumentSynopsisInput input, CancellationToken ct)
    {
        if (!Uri.TryCreate(options.Value.Endpoint, UriKind.Absolute, out var endpoint) || endpoint.Scheme != "https"
            || endpoint.AbsolutePath != Route || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0 || endpoint.UserInfo.Length != 0)
            return null;
        var now = time.GetUtcNow();
        var request = new SynopsisRequest(Protocol, Guid.NewGuid(), now, now.AddSeconds(60), familyId, documentId, fileId,
            input.Text, input.PngPages);
        using var client = clients.CreateClient(HttpClientName);
        using var response = await client.PostAsJsonAsync(endpoint, request, Wire, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.RequestEntityTooLarge)
            throw new DocumentException(413, "document_synopsis_too_large");
        if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "application/json") return null;
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        if (bytes.Length > 8192) return null;
        try
        {
            var result = JsonSerializer.Deserialize<SynopsisReply>(bytes, Wire);
            if (result is null || result.Protocol != Protocol || result.RequestId != request.RequestId || result.FileId != fileId
                || result.DocumentId != documentId || result.Model != "qwen4-ninfer" || result.Profile != "qwen4-synopsis-v1"
                || !Guid.TryParseExact(result.ExecutionId, "N", out var executionId) || executionId == Guid.Empty) return null;
            if (result.Status == "unreadable" && result.Text is null) return new("unreadable", null, result.Profile);
            if (result.Status != "ready" || string.IsNullOrWhiteSpace(result.Text) || result.Text.Length > 240
                || result.Text.Any(char.IsControl)) return null;
            return new("ready", result.Text, result.Profile);
        }
        catch (JsonException) { return null; }
    }

    private sealed record SynopsisRequest(string Protocol, Guid RequestId, DateTimeOffset IssuedAtUtc, DateTimeOffset ExpiresAtUtc,
        Guid HouseholdId, Guid DocumentId, Guid FileId, string? Text, IReadOnlyList<string> PngPages);
    private sealed record SynopsisReply(string Protocol, Guid RequestId, Guid DocumentId, Guid FileId, string Status, string? Text,
        string Model, string Profile, string ExecutionId);
}
