using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using DomusMind.Node.Polling;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

public sealed class ExecutionCoreClientTests
{
    [Fact]
    public async Task Models_use_the_execution_generation_and_fixed_alias_without_a_parent_work_bearer()
    {
        var id = Guid.NewGuid();
        using var handler = new Handler(async request =>
        {
            request.RequestUri!.AbsolutePath.Should().Be($"/node/execution/v1/{id:D}/models");
            request.Headers.Authorization.Should().BeNull();
            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!;
            body["generation"]!.GetValue<long>().Should().Be(7);
            body["request"]!["model"]!.GetValue<string>().Should().Be(NodeExecutionProtocol.ModelAlias);
            body.AsObject().Select(pair => pair.Key).Should().BeEquivalentTo("generation", "request");
            return new(HttpStatusCode.Conflict) { Content = new StringContent("{\"error\":\"stale_execution\"}") };
        });
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://core.invalid") };
        var reply = await new ExecutionCoreClient(http).ModelAsync(id, new(7,
            new JsonObject { ["model"] = NodeExecutionProtocol.ModelAlias, ["stream"] = false }), CancellationToken.None);
        reply.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task Oversized_core_model_responses_are_not_forwarded_into_the_private_engine_channel()
    {
        using var handler = new Handler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent(new string('x', 131073), Encoding.UTF8, "application/json") }));
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://core.invalid") };
        await FluentActions.Awaiting(() => new ExecutionCoreClient(http).ModelAsync(Guid.NewGuid(), new(1, []), CancellationToken.None))
            .Should().ThrowAsync<IOException>();
    }

    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
}
