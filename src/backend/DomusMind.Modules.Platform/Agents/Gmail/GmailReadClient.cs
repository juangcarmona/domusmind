using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace DomusMind.Modules.Platform.Agents.Gmail;

internal sealed class GmailReadClient(HttpClient client)
{
    internal async Task<GmailSearchPage> SearchAsync(string accessToken, string query, string? pageToken, CancellationToken ct)
    {
        var result = await CallAsync(accessToken, "search_threads", new
        {
            query,
            pageSize = 20,
            pageToken = pageToken ?? "",
            view = "THREAD_VIEW_SUMMARY",
        }, ct);
        var page = Read<GmailSearchPage>(result);
        return page with
        {
            Threads = (page.Threads ?? []).Select(Sanitize).ToArray(),
        };
    }

    internal async Task<GmailThread> ReadThreadAsync(string accessToken, string threadId, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(threadId);
        var result = await CallAsync(accessToken, "get_thread", new { threadId, messageFormat = "PLAIN_TEXT" }, ct);
        var thread = Read<GmailThread>(result);
        if (!string.Equals(thread.Id, threadId, StringComparison.Ordinal))
            throw new InvalidDataException("Gmail returned a different thread.");

        return Sanitize(thread);
    }

    private async Task<JsonElement> CallAsync(string accessToken, string name, object arguments, CancellationToken ct)
    {
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromSeconds(8));

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://gmailmcp.googleapis.com/mcp/v1self");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        request.Content = JsonContent.Create(new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "tools/call",
            @params = new { name, arguments },
        });

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, budget.Token);
        response.EnsureSuccessStatusCode();
        await response.Content.LoadIntoBufferAsync(2 * 1024 * 1024, budget.Token);
        var body = await response.Content.ReadAsStringAsync(budget.Token);
        using var envelope = response.Content.Headers.ContentType?.MediaType == "text/event-stream"
            ? ReadEventStream(body)
            : JsonDocument.Parse(body);

        var root = envelope.RootElement;
        if (!root.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.Number || id.GetInt32() != 1
            || !root.TryGetProperty("result", out var result) || result.ValueKind != JsonValueKind.Object
            || result.TryGetProperty("isError", out var failed) && failed.ValueKind == JsonValueKind.True)
            throw new InvalidDataException("Gmail did not complete the read operation.");

        if (result.TryGetProperty("structuredContent", out var structured) && structured.ValueKind == JsonValueKind.Object)
            return structured.Clone();

        if (result.TryGetProperty("content", out var blocks) && blocks.ValueKind == JsonValueKind.Array
            && blocks.GetArrayLength() == 1 && blocks[0].TryGetProperty("text", out var payload)
            && payload.ValueKind == JsonValueKind.String)
        {
            using var document = JsonDocument.Parse(payload.GetString()!);
            return document.RootElement.Clone();
        }

        throw new InvalidDataException("Gmail did not return a readable tool result.");
    }

    private static JsonDocument ReadEventStream(string body)
    {
        foreach (var frame in body.Replace("\r\n", "\n", StringComparison.Ordinal).Split("\n\n"))
        {
            var data = string.Join('\n', frame.Split('\n').Where(line => line.StartsWith("data:", StringComparison.Ordinal))
                .Select(line => line[5..].TrimStart(' ')));
            if (data.Length == 0)
                continue;

            using var message = JsonDocument.Parse(data);
            if (message.RootElement.TryGetProperty("id", out _))
                return JsonDocument.Parse(data);
        }

        throw new InvalidDataException("Gmail did not return a tool response.");
    }

    private static T Read<T>(JsonElement element) =>
        element.Deserialize<T>(JsonSerializerOptions.Web)
        ?? throw new InvalidDataException("Gmail returned an empty tool response.");

    private static GmailThread Sanitize(GmailThread thread) => thread with
    {
        ViewUrl = GmailLink(thread.ViewUrl),
        Messages = (thread.Messages ?? []).Select(message => message with
        {
            ViewUrl = GmailLink(message.ViewUrl),
        }).ToArray(),
    };

    private static string? GmailLink(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == "https"
            && uri.Host == "mail.google.com" && uri.UserInfo.Length == 0 && uri.IsDefaultPort
            ? value
            : null;
}

internal sealed record GmailSearchPage(
    IReadOnlyList<GmailThread>? Threads, string? NextPageToken, JsonElement? OmittedContent)
{
    internal bool IsPartial => NextPageToken is not null || OmittedContent is not null;
}

internal sealed record GmailThread(
    string Id, string? ViewUrl, int? MessageCount, IReadOnlyList<GmailMessage>? Messages);

internal sealed record GmailMessage(string Id, string? Sender, string? Subject, string? Snippet,
    DateTimeOffset? Date, string? PlaintextBody, string? ViewUrl, IReadOnlyList<string>? LabelIds);
