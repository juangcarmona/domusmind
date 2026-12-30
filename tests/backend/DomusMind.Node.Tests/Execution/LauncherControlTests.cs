using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

public sealed class LauncherControlTests
{
    [Fact]
    public async Task Lease_renewal_and_matching_model_reply_share_the_control_connection_and_stop_cancels_execution()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var client = new TcpClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port, timeout.Token);
        using var accepted = await listener.AcceptTcpClientAsync(timeout.Token);
        await using var launcher = new ExecutionChannel(accepted.GetStream());
        await using var node = new ExecutionChannel(client.GetStream());
        using var execution = new CancellationTokenSource();
        var start = LauncherRequestTests.Valid();
        var lease = new ExecutionLeaseWindow(TimeProvider.System, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(15));
        lease.TryRenew(TimeSpan.FromSeconds(15));
        var control = new LauncherControl(launcher, start, lease, execution);
        var reading = control.ReadAsync(timeout.Token);
        await Send(start with { Kind = "renew", SpecificationDigest = null, Question = null, Evidence = null });
        var forwarding = control.ForwardAsync(1, "{\"model\":\"diagnosis\"}", timeout.Token);
        var request = JsonSerializer.Deserialize((await node.ReadAsync(timeout.Token))!, LocalExecutionJson.Default.LocalExecutionMessage);
        request!.Kind.Should().Be("model-request");
        request.CallId.Should().Be(1);
        await Send(new(1, "model-response", start.ExecutionId, start.Generation, start.Profile, CallId: 1, StatusCode: 200, Body: "{}"));
        (await forwarding).StatusCode.Should().Be(200);
        await Send(new(1, "stop", start.ExecutionId, start.Generation, start.Profile));
        await reading;
        control.StopRequested.Should().BeTrue();
        execution.IsCancellationRequested.Should().BeTrue();
        Task Send(LocalExecutionMessage value) => node.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(value,
            LocalExecutionJson.Default.LocalExecutionMessage), timeout.Token);
    }

    [Fact]
    public async Task A_different_generation_cannot_renew_or_deliver_a_model_reply()
    {
        var start = LauncherRequestTests.Valid();
        var stream = new MemoryStream();
        await using var channel = new ExecutionChannel(stream);
        await channel.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(new LocalExecutionMessage(1, "renew", start.ExecutionId,
            start.Generation + 1, start.Profile, LeaseMilliseconds: 15000), LocalExecutionJson.Default.LocalExecutionMessage), CancellationToken.None);
        stream.Position = 0;
        using var execution = new CancellationTokenSource();
        var lease = new ExecutionLeaseWindow(TimeProvider.System, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(15));
        var control = new LauncherControl(channel, start, lease, execution);
        await FluentActions.Awaiting(() => control.ReadAsync(CancellationToken.None)).Should().ThrowAsync<InvalidDataException>();
        execution.IsCancellationRequested.Should().BeTrue();
        control.StopRequested.Should().BeFalse();
    }
}
