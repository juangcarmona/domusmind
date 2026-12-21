using System.Net;
using System.Text;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Infrastructure.Integrations.Knowledge;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Tests.Integrations.Knowledge;

public sealed class YakerClientTests
{
    [Fact]
    public async Task PublishAndSearch_UseDistinctServiceTokensAndReuseThem()
    {
        var tokenCalls = new List<string>();
        var apiCalls = new List<(string Path, string? Bearer, string? Body)>();
        var identity = new Handler(async request =>
        {
            var form = await request.Content!.ReadAsStringAsync();
            var publisher = form.Contains("client_id=publisher", StringComparison.Ordinal);
            tokenCalls.Add(publisher ? "publisher" : "reader");
            return Json(HttpStatusCode.OK, publisher
                ? """{"access_token":"writer-token","expires_in":300}"""
                : """{"access_token":"reader-token","expires_in":300}""");
        });
        var api = new Handler(async request =>
        {
            apiCalls.Add((request.RequestUri!.AbsolutePath, request.Headers.Authorization?.Parameter,
                request.Content is null ? null : await request.Content.ReadAsStringAsync()));
            return request.Method == HttpMethod.Post
                ? Json(HttpStatusCode.OK, """{"results":[]}""")
                : Json(HttpStatusCode.Accepted,
                    """{"id":"01a00000-0000-0000-0000-000000000001","sourceKey":"sample.md","revision":"r1","state":"ready","activeRevision":"r1","failure":null}""");
        });
        var factory = new TestClients(identity, api);
        var options = Options.Create(OptionsForTest());
        var client = new YakerClient(factory, new YakerTokenProvider(factory, options, TimeProvider.System), options);

        var publication = await client.PublishAsync("sample.md", new("r1", "text/markdown", "Example", null, null));
        await client.GetOperationAsync(publication.Id);
        await client.SearchAsync("Example", YakerSearchMode.Text, 5);
        await client.SearchAsync("Example", YakerSearchMode.Semantic, 5);

        Assert.Equal(["publisher", "reader"], tokenCalls);
        Assert.Equal(["writer-token", "writer-token", "reader-token", "reader-token"], apiCalls.Select(x => x.Bearer));
        Assert.All(apiCalls, call => Assert.StartsWith("/v1/domains/household-documents-dev/", call.Path));
        using var published = JsonDocument.Parse(apiCalls[0].Body!);
        Assert.Equal(JsonValueKind.Null, published.RootElement.GetProperty("expectedRevision").ValueKind);
        using var searched = JsonDocument.Parse(apiCalls[3].Body!);
        Assert.Equal("semantic", searched.RootElement.GetProperty("mode").GetString());
    }

    [Fact]
    public async Task Search_WhenYakerDeniesAccess_ReturnsAStableErrorWithoutResponseText()
    {
        var factory = new TestClients(
            new Handler(_ => Task.FromResult(Json(HttpStatusCode.OK,
                """{"access_token":"test-token","expires_in":300}"""))),
            new Handler(_ => Task.FromResult(Json(HttpStatusCode.Forbidden,
                """{"error":{"code":"forbidden","message":"private diagnostic","retryable":false}}"""))));
        var options = Options.Create(OptionsForTest());
        var client = new YakerClient(factory, new YakerTokenProvider(factory, options, TimeProvider.System), options);

        var error = await Assert.ThrowsAsync<YakerRequestException>(() => client.SearchAsync("test", YakerSearchMode.Text, 5));

        Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
        Assert.Equal("forbidden", error.Code);
        Assert.False(error.Retryable);
        Assert.DoesNotContain("private diagnostic", error.Message);
    }

    [Fact]
    public void Configuration_RejectsSharedIdentityAndNonLoopbackHttp()
    {
        var options = OptionsForTest();
        Assert.True(options.IsValid());
        options.Reader.ClientId = options.Publisher.ClientId;
        Assert.False(options.IsValid());
        options.Reader.ClientId = "reader";
        options.TokenEndpoint = "http://identity.example/token";
        Assert.False(options.IsValid());
    }

    private static YakerOptions OptionsForTest() => new()
    {
        Enabled = true,
        BaseUrl = "http://127.0.0.1:8081/",
        TokenEndpoint = "http://127.0.0.1:18083/token",
        Domain = "household-documents-dev",
        Publisher = new() { ClientId = "publisher", ClientSecret = "publisher-test-secret" },
        Reader = new() { ClientId = "reader", ClientSecret = "reader-test-secret" },
    };

    private static HttpResponseMessage Json(HttpStatusCode status, string body) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };

    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }

    private sealed class TestClients(HttpMessageHandler identity, HttpMessageHandler api) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(name switch
        {
            YakerTokenProvider.HttpClientName => identity,
            YakerClient.HttpClientName => api,
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        }, false);
    }
}
