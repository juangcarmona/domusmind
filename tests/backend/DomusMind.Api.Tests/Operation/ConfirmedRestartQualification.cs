using System.Net;
using System.Text.Json;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Actions;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed class NodeActionLiveFactAttribute : FactAttribute
{
    public NodeActionLiveFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("DOMUSMIND_NODE_ACTION_LIVE") != "1")
            Skip = "Opt in to one disposable local user service with DOMUSMIND_NODE_ACTION_LIVE=1.";
    }
}

public sealed partial class NodeCoreEndToEndPostgreSqlTests
{
    [NodeActionLiveFact]
    public async Task One_confirmed_restart_changes_a_real_disposable_user_unit_and_recovery_never_restarts_it()
    {
        if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException("This qualification uses a transient systemd user unit.");
        await using var service = await DisposableUserService.StartAsync();
        var controls = new SystemctlUnitControl(service.Systemctl);
        await using var world = await World.StartAsync(controls, service.Journal, service.Unit, service.PolicyPath);
        await world.EnrolAsync();
        await world.GrantAsync(NodeCatalogue.RestartService);
        var before = await service.InvocationAsync();
        before.Should().NotBeNullOrWhiteSpace();
        var arguments = new Dictionary<string, string> { ["unit"] = service.Unit };
        using var proposal = await world.AgentPostAsync("changes/proposals", new { capabilityId = NodeCatalogue.RestartService, arguments });
        proposal.EnsureSuccessStatusCode();
        using var preview = JsonDocument.Parse(await proposal.Content.ReadAsStringAsync());
        preview.RootElement.GetProperty("changeText").GetString().Should().Contain(service.Unit).And.Contain("node-a");
        service.Starts.Should().Be(1);

        // Human authentication/confirmation is a stand-in; the core's exact-text confirmation handler is real.
        var confirmation = await world.ConfirmRestartAsync(service.Unit);
        (await world.RequestRestartAsync(confirmation, service.Unit)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await world.RequestRestartAsync(confirmation, service.Unit)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        await world.Poller.PollOnceAsync(CancellationToken.None);
        await service.WaitForStartsAsync(2);
        var after = await service.InvocationAsync();
        after.Should().NotBe(before);
        var request = (await world.RequestsAsync()).Single();
        request.State.Should().Be(RequestState.Completed);
        request.Outcome.Should().Be("Succeeded");
        request.ConfirmationId.Should().Be(confirmation);
        await using var db = world.Host.NewContext();
        var observation = await db.Observations.SingleAsync();
        observation.Source.Should().Be("node:node-a/restart-service");
        observation.PolicyVersion.Should().Be("658-user-test");
        JsonDocument.Parse(observation.ValueJson).RootElement.GetProperty("active").GetString().Should().Be("active");

        // Recreate the runner and durable store as after process recovery; the same key returns the stored receipt.
        var store = new FileIdempotencyStore(service.Journal);
        var runner = new ActionRunner(controls, store, Samples.Reporter());
        var policy = PolicyLoader.Load(service.PolicyPath);
        var delivered = new NodeRequest(request.Id.ToString(), request.IdempotencyKey, NodeCatalogue.RestartService, arguments);
        (await runner.RunAsync(delivered, policy, CancellationToken.None)).Status.Should().Be(NodeResultStatus.Succeeded);
        await world.Poller.PollOnceAsync(CancellationToken.None);

        // An intent without a receipt is Unknown, including after reopening the journal. No automatic repeat.
        var interrupted = delivered with { RequestId = Guid.NewGuid().ToString(), IdempotencyKey = Guid.NewGuid().ToString("N") };
        store.Begin(interrupted.IdempotencyKey);
        var recovered = new ActionRunner(controls, new FileIdempotencyStore(service.Journal), Samples.Reporter());
        var unknown = await recovered.RunAsync(interrupted, policy, CancellationToken.None);
        unknown.Status.Should().Be(NodeResultStatus.Unknown);
        unknown.ReasonCode.Should().Be("interrupted");

        var deniedUnit = "domusmind-658-denied-" + Guid.NewGuid().ToString("N") + ".service";
        var forbidden = delivered with { IdempotencyKey = Guid.NewGuid().ToString("N"), Arguments = new() { ["unit"] = deniedUnit } };
        (await recovered.RunAsync(forbidden, policy, CancellationToken.None)).Status.Should().Be(NodeResultStatus.Refused);
        service.Starts.Should().Be(2);
        (await service.InvocationAsync()).Should().Be(after);
        (await world.RequestsAsync()).Should().ContainSingle();
        if (Environment.GetEnvironmentVariable("DOMUSMIND_NODE_ACTION_EVIDENCE") is { Length: > 0 } path)
        {
            await using var output = new FileStream(path, new FileStreamOptions {
                Mode = FileMode.CreateNew, Access = FileAccess.Write,
                UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
            });
            await JsonSerializer.SerializeAsync(output, new {
                physicalHost = Environment.MachineName, finishedAt = DateTimeOffset.UtcNow,
                service.Unit, initialInvocation = before, restartedInvocation = after, service.Starts,
                request.Id, request.ConfirmationId, request.Outcome, observation.Source, observation.ObservedAt,
                observation.PolicyVersion, observation.ValueJson, interruptedOutcome = unknown.Status.ToString(),
                boundary = "Synthetic operator-agent gate and human confirmation. Real transient user-manager unit, not system-manager polkit or resident-node confinement."
            }, new JsonSerializerOptions { WriteIndented = true });
        }
    }
}
