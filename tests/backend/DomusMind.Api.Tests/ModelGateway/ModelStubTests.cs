using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Tests.Platform;
using DomusMind.Dev.ModelStub;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Api.Tests.ModelGateway;

/// <summary>The development stub answers like an OpenAI-compatible server, deterministically, without echoing the request.</summary>
public sealed class ModelStubTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string ApiKey = "stub-test-key-not-used-anywhere-else";

    private static async Task<(WebApplication App, HttpClient Client)> StartStubAsync()
    {
        var app = ModelStubApp.Create([], builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Stub:ApiKey"] = ApiKey });
        });
        await app.StartAsync();
        return (app, app.GetTestClient());
    }

    private static HttpRequestMessage Chat(string content, string? key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/v1/chat/completions")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new { model = "dev-stub-1", messages = new[] { new { role = "user", content } } }),
                Encoding.UTF8, "application/json"),
        };
        if (key is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        return request;
    }

    [Fact]
    public async Task The_stub_refuses_a_missing_or_wrong_api_key()
    {
        var (app, client) = await StartStubAsync();
        await using var _ = app;

        (await client.SendAsync(Chat("Hello", null))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.SendAsync(Chat("Hello", "wrong-key"))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.SendAsync(Chat("Hello", ApiKey))).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_stub_answers_deterministically_as_dev_stub_1_and_never_echoes_the_request()
    {
        var (app, client) = await StartStubAsync();
        await using var _ = app;
        var marker = $"marker-{Guid.NewGuid():N}";

        var first = await (await client.SendAsync(Chat(marker, ApiKey))).Content.ReadAsStringAsync();
        var second = await (await client.SendAsync(Chat(marker, ApiKey))).Content.ReadAsStringAsync();

        first.Should().Be(second);
        first.Should().NotContain(marker);
        using var json = JsonDocument.Parse(first);
        json.RootElement.GetProperty("object").GetString().Should().Be("chat.completion");
        json.RootElement.GetProperty("model").GetString().Should().Be("dev-stub-1");
        json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString().Should().StartWith("STUB: ");
        json.RootElement.GetProperty("usage").GetProperty("prompt_tokens").GetInt32().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task The_stub_has_a_health_endpoint()
    {
        var (app, client) = await StartStubAsync();
        await using var _ = app;

        (await client.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Behind_the_gateway_the_stub_answers_as_a_stub_and_a_wrong_key_is_model_unavailable()
    {
        var (stub, stubClient) = await StartStubAsync();
        await using var _ = stub;
        var handler = stub.GetTestServer().CreateHandler();
        var promptMarker = $"prompt-{Guid.NewGuid():N}";

        await using (var host = await GatewayHost.StartAsync(database, handler,
            [new("dev-stub", "http://stub.test/v1", ["dev-stub-1"], IsStub: true, ApiKey: ApiKey)], environment: "Development"))
        {
            var (token, _) = await GatewayHost.ClaimedWorkAsync(host);
            var response = await host.Client.SendAsync(GatewayHost.Chat(host, token, content: promptMarker, model: "dev-stub-1"));
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Headers.GetValues(ModelGatewayHeaders.Endpoint).Should().Equal("dev-stub");
            response.Headers.GetValues(ModelGatewayHeaders.AnsweredBy).Should().Equal(AnsweredByKinds.Stub);
            body.Should().Contain("STUB: ").And.NotContain(promptMarker);
        }

        await using var wrongKey = await GatewayHost.StartAsync(database, handler,
            [new("dev-stub", "http://stub.test/v1", ["dev-stub-1"], IsStub: true, ApiKey: "not-the-stub-key")], environment: "Development");
        var (wrongToken, _) = await GatewayHost.ClaimedWorkAsync(wrongKey);
        var refused = await wrongKey.Client.SendAsync(GatewayHost.Chat(wrongKey, wrongToken, model: "dev-stub-1"));

        refused.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await GatewayHost.ErrorCodeAsync(refused)).Should().Be(AgentOutcomeCodes.ModelUnavailable);
    }
}
