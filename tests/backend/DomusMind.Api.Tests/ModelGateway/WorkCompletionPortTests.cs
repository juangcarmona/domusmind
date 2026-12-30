using System.Net;
using System.Text.Json.Nodes;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.ModelGateway.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.ModelGateway;

public sealed class WorkCompletionPortTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly EndpointSetting Local = new("local-work", "http://upstream.test/v1", ["model-a"]);
    private static JsonObject Request() => new()
    {
        ["model"] = "model-a", ["stream"] = false,
        ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = "Synthetic bounded question." })
    };

    [Fact]
    public async Task Trusted_core_port_uses_the_same_lease_routing_accounting_and_receipts_as_the_http_route()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await GatewayHost.StartAsync(database, upstream, [Local]);
        await host.PostRequestAsync(AgentApiHost.Alice, "Synthetic request");
        var claim = (await host.ClaimAsync())!;
        using var scope = host.Services.CreateScope();
        var port = scope.ServiceProvider.GetRequiredService<IWorkChatCompletion>();
        var response = await port.CompleteAsync(claim.Item.Id, claim.Item.Generation, Request(), CancellationToken.None);

        response.StatusCode.Should().Be(200);
        response.EndpointName.Should().Be("local-work");
        upstream.Calls.Should().ContainSingle();
        var receipts = await GatewayHost.ModelCallsAsync(database);
        receipts.Should().ContainSingle().Which["item_id"].Should().Be(claim.Item.Id);
        receipts[0]["prompt_tokens"].Should().Be(7);
        receipts[0]["completion_tokens"].Should().Be(3);

        var streaming = Request();
        streaming["stream"] = true;
        (await port.CompleteAsync(claim.Item.Id, claim.Item.Generation, streaming, CancellationToken.None)).StatusCode.Should().Be(400);
        (await port.CompleteAsync(claim.Item.Id, claim.Item.Generation + 1, Request(), CancellationToken.None)).StatusCode.Should().Be(409);
        using var cancel = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"/api/agent-requests/{claim.Item.Id}/cancel", AgentApiHost.Alice));
        cancel.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await port.CompleteAsync(claim.Item.Id, claim.Item.Generation, Request(), CancellationToken.None)).StatusCode.Should().Be(409);
        upstream.Calls.Should().ContainSingle();
    }

    [Fact]
    public async Task Caller_disconnect_keeps_a_charged_attempt_receipt_with_unknown_usage()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var upstream = new FakeUpstream(async (_, ct) =>
        {
            started.TrySetResult();
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            return FakeUpstream.Json(HttpStatusCode.OK, "{}");
        });
        await using var host = await GatewayHost.StartAsync(database, upstream, [Local]);
        await host.PostRequestAsync(AgentApiHost.Alice, "Synthetic interrupted request");
        var claim = (await host.ClaimAsync())!;
        using var scope = host.Services.CreateScope();
        var port = scope.ServiceProvider.GetRequiredService<IWorkChatCompletion>();
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var call = port.CompleteAsync(claim.Item.Id, claim.Item.Generation, Request(), stop.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(3));
        stop.Cancel();
        await FluentActions.Awaiting(() => call).Should().ThrowAsync<OperationCanceledException>();

        var receipt = (await GatewayHost.ModelCallsAsync(database)).Should().ContainSingle().Subject;
        receipt["status"].Should().Be("cancelled");
        receipt["prompt_tokens"].Should().BeNull();
        receipt["completion_tokens"].Should().BeNull();
        upstream.Calls.Should().ContainSingle();
    }
}
