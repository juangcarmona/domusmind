using System.Text.Json.Nodes;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class IsolatedExecutionTests
{
    private sealed class ModelPort : IWorkChatCompletion
    {
        public List<(Guid Id, int Generation, JsonObject Body)> Calls { get; } = [];
        public Action? DuringCall { get; set; }
        public Task<WorkChatCompletionResponse> CompleteAsync(Guid id, int generation, JsonObject body, CancellationToken ct)
        {
            Calls.Add((id, generation, (JsonObject)body.DeepClone()));
            DuringCall?.Invoke();
            return Task.FromResult(new WorkChatCompletionResponse(200, "{\"content\":\"private late model result\"}", "local-fixture", "real"));
        }
    }

    private static JsonObject ModelRequest(string alias = NodeExecutionProtocol.ModelAlias) => new()
    {
        ["model"] = alias, ["stream"] = false, ["max_tokens"] = 99999,
        ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = "Synthetic evidence only." })
    };

    private static CompleteExecutionModel.Handler ModelHandler(World world, ModelPort port) => new(
        world.Fixture.Db, world.Access, world.Authority, world.Authority, world.Fixture.Time, port);

    [Fact]
    public async Task Node_model_boundary_derives_parent_work_and_model_and_caps_output_without_a_work_token()
    {
        await using var world = await World.CreateAsync();
        var actor = world.Actor();
        var id = (await world.RequestAsync(actor)).ExecutionId!.Value;
        await world.ClaimAsync();
        var port = new ModelPort();
        var handler = ModelHandler(world, port);
        var request = ModelRequest();
        (await handler.Handle(new(world.NodeId, id, new(1, request)), CancellationToken.None)).StatusCode.Should().Be(409);
        port.Calls.Should().BeEmpty("no model call precedes the observed start");
        await world.EventAsync(id, 1, "Starting");
        (await handler.Handle(new(world.NodeId, id, new(1, request)), CancellationToken.None)).StatusCode.Should().Be(200);
        var call = port.Calls.Should().ContainSingle().Which;
        call.Id.Should().Be(actor.RootId);
        call.Generation.Should().Be(actor.Generation);
        call.Body["model"]!.GetValue<string>().Should().Be("model-a");
        call.Body["max_tokens"]!.GetValue<int>().Should().Be(NodeExecutionProtocol.MaximumCompletionTokens);
        request["model"]!.GetValue<string>().Should().Be(NodeExecutionProtocol.ModelAlias);
    }

    [Fact]
    public async Task Model_alias_streaming_or_nested_tool_type_cannot_bypass_the_fixed_model_boundary()
    {
        await using var world = await World.CreateAsync();
        var id = (await world.RequestAsync(world.Actor())).ExecutionId!.Value;
        await world.ClaimAsync();
        await world.EventAsync(id, 1, "Starting");
        var port = new ModelPort();
        var handler = ModelHandler(world, port);
        var alias = ModelRequest("another-provider/model");
        (await handler.Handle(new(world.NodeId, id, new(1, alias)), CancellationToken.None)).StatusCode.Should().Be(400);
        var stream = ModelRequest();
        stream["stream"] = true;
        (await handler.Handle(new(world.NodeId, id, new(1, stream)), CancellationToken.None)).StatusCode.Should().Be(400);
        var tool = ModelRequest();
        tool["tools"] = new JsonArray(new JsonObject { ["type"] = 42 });
        (await handler.Handle(new(world.NodeId, id, new(1, tool)), CancellationToken.None)).StatusCode.Should().Be(400);
        (await handler.Handle(new(world.NodeId, id, new(2, ModelRequest())), CancellationToken.None)).StatusCode.Should().Be(409);
        port.Calls.Should().BeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Revocation_or_execution_lease_loss_during_inference_withholds_the_private_result(bool revoke)
    {
        await using var world = await World.CreateAsync();
        var id = (await world.RequestAsync(world.Actor())).ExecutionId!.Value;
        await world.ClaimAsync();
        await world.EventAsync(id, 1, "Starting");
        var port = new ModelPort { DuringCall = () =>
        {
            if (revoke) world.Authority.Current = false;
            else world.Fixture.Time.Advance(TimeSpan.FromSeconds(16));
        } };
        var response = await ModelHandler(world, port).Handle(new(world.NodeId, id, new(1, ModelRequest())), CancellationToken.None);
        response.StatusCode.Should().Be(409);
        response.Body.Should().NotContain("private late model result");
        port.Calls.Should().ContainSingle();
    }
}
