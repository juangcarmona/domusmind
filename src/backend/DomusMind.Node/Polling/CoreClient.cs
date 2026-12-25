using System.Text;
using System.Text.Json;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

/// <summary>The node's three calls to the core. Every call is outbound; a non-success status throws <see cref="HttpRequestException"/>.</summary>
public sealed class CoreClient(HttpClient http)
{
    public async Task EnrolAsync(string token, string nodeName, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.Serialize(new NodeEnrolment(token, nodeName), NodeProtocolJson.Default.NodeEnrolment);
        using var response = await http.PostAsync(NodeRoutes.Enrol, Json(body), cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<NodeRequest>> ClaimAsync(CancellationToken cancellationToken)
    {
        using var response = await http.PostAsync(NodeRoutes.Claim, Json("{}"), cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync(stream, NodeProtocolJson.Default.NodeRequestArray, cancellationToken) ?? [];
    }

    public async Task ReportAsync(NodeResult result, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.Serialize(result, NodeProtocolJson.Default.NodeResult);
        using var response = await http.PostAsync(NodeRoutes.Results, Json(body), cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");
}
