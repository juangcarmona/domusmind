using System.Net;
using System.Text;
using System.Text.Json;
using DomusMind.Modules.Platform.Agents.Gmail;

namespace DomusMind.Platform.Tests;

public sealed class GmailReadClientTests
{
    [Fact]
    public async Task SearchReportsOmissionsAndContinuationWithoutTreatingThreadTotalsAsMatches()
    {
        using var wire = new Wire(
            """
            {"jsonrpc":"2.0","id":1,"result":{"structuredContent":{
              "threads":[{"id":"thread","messageCount":9,"viewUrl":"https://mail.google.com/mail/u/0/#all/thread"}],
              "nextPageToken":"continue","omittedContent":{"omittedReasonCounts":{}}}}}
            """);
        using var http = new HttpClient(wire);
        var page = await new GmailReadClient(http).SearchAsync("test-token", "from:gem@example.test", null, default);

        Assert.True(page.IsPartial);
        Assert.Equal("continue", page.NextPageToken);
        Assert.Equal(9, Assert.Single(page.Threads!).MessageCount);
        Assert.Equal("search_threads", wire.Tool);
        Assert.Equal("from:gem@example.test", wire.Arguments.GetProperty("query").GetString());
    }

    [Fact]
    public async Task ThreadReadUsesPlainTextAndRejectsNonGmailLinks()
    {
        using var wire = new Wire(
            """
            {"jsonrpc":"2.0","id":1,"result":{"structuredContent":{
               "id":"thread","viewUrl":"https://mail.google.com/mail/u/0/#all/thread",
               "messages":[{"id":"message","plaintextBody":"Confirmed","htmlBody":"ignored",
                  "viewUrl":"https://unrelated.example.test/","attachments":[{"filename":"ignored"}]}]}}}
            """);
        using var http = new HttpClient(wire);
        var thread = await new GmailReadClient(http).ReadThreadAsync("test-token", "thread", default);

        Assert.Equal("get_thread", wire.Tool);
        Assert.Equal("PLAIN_TEXT", wire.Arguments.GetProperty("messageFormat").GetString());
        var message = Assert.Single(thread.Messages!);
        Assert.Equal("Confirmed", message.PlaintextBody);
        Assert.Null(message.ViewUrl);
    }

    [Fact]
    public async Task MultiAccountSearchKeepsResultsWhenOtherMailboxesAreUnavailable()
    {
        using var wire = new Wire(
            """
            {"jsonrpc":"2.0","id":1,"result":{"structuredContent":{
              "threads":[{"id":"thread"}],"nextPageToken":"continue"}}}
            """);
        using var http = new HttpClient(wire);
        var reader = new GmailMailboxReader(new GmailReadClient(http));
        AuthorizedGmailMailbox[] mailboxes =
        [
            new(Guid.NewGuid(), "one@example.test", "ok"),
            new(Guid.NewGuid(), "two@example.test", "expired"),
            new(Guid.NewGuid(), "three@example.test", null),
        ];

        var results = await reader.SearchAsync(mailboxes, "newer_than:7d", default);

        Assert.Equal(mailboxes.Select(mailbox => mailbox.Address), results.Select(result => result.Address));
        Assert.Equal([GmailMailboxCoverage.Partial, GmailMailboxCoverage.Unavailable, GmailMailboxCoverage.Unavailable],
            results.Select(result => result.Coverage));
        Assert.Equal("thread", Assert.Single(results[0].Threads).Id);
        Assert.Empty(results[1].Threads);
        Assert.Empty(results[2].Threads);
    }

    private sealed class Wire(string response) : HttpMessageHandler
    {
        internal string? Tool { get; private set; }
        internal JsonElement Arguments { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://gmailmcp.googleapis.com/mcp/v1self", request.RequestUri!.AbsoluteUri);
            if (request.Headers.Authorization?.Parameter == "expired")
                return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var parameters = json.RootElement.GetProperty("params");
            Tool = parameters.GetProperty("name").GetString();
            Arguments = parameters.GetProperty("arguments").Clone();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response, Encoding.UTF8, "application/json"),
            };
        }
    }
}
