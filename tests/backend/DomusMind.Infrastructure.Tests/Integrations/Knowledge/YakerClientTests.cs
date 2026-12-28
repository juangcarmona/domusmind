using System.Net;
using System.Text;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Infrastructure.Integrations.Knowledge;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Tests.Integrations.Knowledge;

public sealed class YakerClientTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("revision-retirement-v1", false)]
    [InlineData("source-retirement-v1", true)]
    [InlineData("source-retirement-v1, revision-retirement-v1", false)]
    public async Task PermanentSourceRetirementRequiresItsOwnExactConfirmation(string? semantics, bool expected)
    {
        var identity = new Handler(_ => Task.FromResult(Json(HttpStatusCode.OK,
            """{"access_token":"writer-token","expires_in":300}""")));
        var api = new Handler(request =>
        {
            Assert.Equal(HttpMethod.Put, request.Method);
            Assert.Equal("/v1/domains/household-documents-dev/retired-sources/document-fixture", request.RequestUri!.AbsolutePath);
            Assert.Equal("writer-token", request.Headers.Authorization?.Parameter);
            var response = new HttpResponseMessage(HttpStatusCode.NoContent);
            if (semantics is not null) response.Headers.TryAddWithoutValidation("Yaker-Withdrawal-Semantics", semantics);
            return Task.FromResult(response);
        });
        var clients = new TestClients(identity, api);
        var options = Options.Create(OptionsForTest());
        var client = new YakerClient(clients, new YakerTokenProvider(clients, options, TimeProvider.System), options);
        Assert.Equal(expected, (await client.RetireSourceAsync("document-fixture")).Confirmed);
    }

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
    public async Task RestrictedSearch_UsesExactPairsAndNeverFallsBackWhenUnavailable()
    {
        var requests = new List<string>();
        var status = HttpStatusCode.OK;
        var api = new Handler(async request =>
        {
            requests.Add(request.RequestUri!.AbsolutePath);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("reader-token", request.Headers.Authorization?.Parameter);
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            var pairs = body.RootElement.GetProperty("sourceRevisions");
            Assert.Equal(1, pairs.GetArrayLength());
            Assert.Equal("document-one", pairs[0].GetProperty("sourceKey").GetString());
            Assert.Equal("r2", pairs[0].GetProperty("revision").GetString());
            return Json(status, status == HttpStatusCode.OK
                ? """{"results":[{"text":"Lentejas","sourceKey":"document-one","revision":"r2","reference":null,"startLine":1,"endLine":1}]}"""
                : """{"error":{"code":"not_found","retryable":false,"requestId":"candidate-request"}}""");
        });
        var factory = new TestClients(new Handler(_ => Task.FromResult(Json(HttpStatusCode.OK,
            """{"access_token":"reader-token","expires_in":300}"""))), api);
        var options = Options.Create(OptionsForTest());
        var client = new YakerClient(factory, new YakerTokenProvider(factory, options, TimeProvider.System), options);
        var scope = new[] { new YakerSourceRevision("document-one", "r2") };

        var result = Assert.Single(await client.SearchRestrictedAsync("Lentejas", YakerSearchMode.Text, 5, scope));
        Assert.Null(result.Reference);
        Assert.Equal(1, result.StartLine);
        status = HttpStatusCode.NotFound;
        var failure = await Assert.ThrowsAsync<YakerRequestException>(() =>
            client.SearchRestrictedAsync("Lentejas", YakerSearchMode.Text, 5, scope));

        Assert.Equal("candidate-request", failure.RequestId);
        Assert.Equal(HttpStatusCode.NotFound, failure.StatusCode);
        Assert.Equal(2, requests.Count);
        Assert.All(requests, path => Assert.Equal("/v1/domains/household-documents-dev/search/restricted", path));
    }

    [Fact]
    public async Task RestrictedSearch_ChecksPairCountAndSerializedBytesIndependently()
    {
        var lengths = new List<int>();
        var api = new Handler(async request =>
        {
            lengths.Add((await request.Content!.ReadAsByteArrayAsync()).Length);
            return Json(HttpStatusCode.OK, """{"results":[]}""");
        });
        var factory = new TestClients(new Handler(_ => Task.FromResult(Json(HttpStatusCode.OK,
            """{"access_token":"reader-token","expires_in":300}"""))), api);
        var options = Options.Create(OptionsForTest());
        var client = new YakerClient(factory, new YakerTokenProvider(factory, options, TimeProvider.System), options);
        const string query = "😀";
        var allowedCount = Enumerable.Repeat(new YakerSourceRevision("doc", "r"), 256).ToArray();
        await client.SearchRestrictedAsync(query, YakerSearchMode.Text, 5, allowedCount);
        var tooMany = await Assert.ThrowsAsync<YakerRequestException>(() => client.SearchRestrictedAsync(query,
            YakerSearchMode.Text, 5, [.. allowedCount, allowedCount[0]]));
        Assert.Equal("invalid_source_scope", tooMany.Code);

        await client.SearchRestrictedAsync(query, YakerSearchMode.Text, 5, []);
        var emptyLength = lengths[^1];
        await client.SearchRestrictedAsync(new string('x', 65_536 - emptyLength) + query, YakerSearchMode.Text, 5, []);
        Assert.Equal(65_536, lengths[^1]);
        var tooLarge = await Assert.ThrowsAsync<YakerRequestException>(() => client.SearchRestrictedAsync(
            new string('x', 65_537 - emptyLength) + query, YakerSearchMode.Text, 5, []));
        Assert.Equal("source_too_large", tooLarge.Code);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, tooLarge.StatusCode);
        Assert.Equal(3, lengths.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.NoContent, null, false)]
    [InlineData(HttpStatusCode.NoContent, "different-protocol", false)]
    [InlineData(HttpStatusCode.NoContent, "revision-retirement-v1, different-protocol", false)]
    [InlineData(HttpStatusCode.OK, "revision-retirement-v1", false)]
    [InlineData(HttpStatusCode.NoContent, "revision-retirement-v1", true)]
    public async Task UnknownAdmissionRequiresAnExplicitExactRetirementReceipt(HttpStatusCode status, string? semantics,
        bool confirmed)
    {
        var count = 0;
        var api = new Handler(request =>
        {
            count++;
            Assert.Equal(HttpMethod.Delete, request.Method);
            Assert.Equal("/v1/domains/household-documents-dev/sources/document-one", request.RequestUri!.AbsolutePath);
            Assert.Equal("?expectedRevision=rev%26one", request.RequestUri.Query);
            Assert.Equal("writer-token", request.Headers.Authorization?.Parameter);
            var response = new HttpResponseMessage(status);
            if (semantics is not null) response.Headers.TryAddWithoutValidation("Yaker-Withdrawal-Semantics", semantics);
            return Task.FromResult(response);
        });
        var factory = new TestClients(new Handler(_ => Task.FromResult(Json(HttpStatusCode.OK,
            """{"access_token":"writer-token","expires_in":300}"""))), api);
        var options = Options.Create(OptionsForTest());
        var client = new YakerClient(factory, new YakerTokenProvider(factory, options, TimeProvider.System), options);

        Assert.Equal(confirmed, await client.RetireExactRevisionAsync("document-one", "rev&one"));
        await client.WithdrawAsync("document-one", "rev&one");
        Assert.Equal(2, count);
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
