using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DomusMind.Api.Tests.Platform;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.ModelGateway;

[SupportedOSPlatform("linux")]
internal static class NativeLauncherQualification
{
    internal static async Task RunAsync(AgentApiHost core, AgentApiDatabase database, string token, Guid workId,
        string model, string engine, string worker)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(110));
        var ct = timeout.Token;
        await using var launcher = await NativeLauncherProcess.StartAsync(engine, worker, ct);
        var code = Guid.NewGuid().ToString("N");
        var start = Start(code);
        launcher.Executions.Add(start.ExecutionId);
        var calls = new List<(int Tools, string Body)>();
        LocalExecutionMessage terminal;
        await using (var channel = await launcher.ConnectAsync(ct))
        {
            await NativeLauncherProcess.SendAsync(channel, start, ct);
            using var renewing = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var renewal = RenewAsync(channel, start, renewing.Token);
            try
            {
                while (true)
                {
                    var message = await NativeLauncherProcess.ReadAsync(channel, ct);
                    if (message.Kind == "finished") { terminal = message; break; }
                    if (message.Kind != "model-request") continue;
                    var body = JsonNode.Parse(message.Body!)!.AsObject();
                    body["model"]!.GetValue<string>().Should().Be(NodeExecutionProtocol.ModelAlias);
                    calls.Add((body["messages"]!.AsArray().Count(m => m?["role"]?.GetValue<string>() == "tool"), body.ToJsonString()));
                    body["model"] = model;
                    using var request = core.WithBearer(HttpMethod.Post, GatewayHost.ChatPath, token);
                    request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
                    using var response = await core.Client.SendAsync(request, ct);
                    await NativeLauncherProcess.SendAsync(channel, new(1, "model-response", start.ExecutionId, start.Generation,
                        start.Profile, CallId: message.CallId, StatusCode: (int)response.StatusCode, Body: await response.Content.ReadAsStringAsync(ct)), ct);
                }
            }
            finally
            {
                renewing.Cancel();
                try { await renewal; } catch (OperationCanceledException) { }
            }
        }
        terminal.State.Should().Be("Succeeded");
        terminal.ProcessStopped.Should().BeTrue();
        var result = JsonSerializer.Deserialize(terminal.Body!, LocalExecutionJson.Default.LocalEngineResult)!;
        result.Succeeded.Should().BeTrue();
        result.Interpretation.Should().Contain(code);
        calls.Count.Should().BeInRange(2, 4);
        calls.First().Body.Should().NotContain(code);
        calls.Should().Contain(c => c.Tools > 0);
        await using (var replay = await launcher.ConnectAsync(ct))
        {
            await NativeLauncherProcess.SendAsync(replay, start with { Generation = start.Generation + 1 }, ct);
            var refused = await NativeLauncherProcess.ReadAsync(replay, ct);
            refused.Kind.Should().Be("finished");
            refused.State.Should().Be("Unknown");
            refused.ProcessStopped.Should().BeTrue();
        }
        var cancellation = Start("Synthetic cancellation: report the original readings.");
        launcher.Executions.Add(cancellation.ExecutionId);
        await using (var channel = await launcher.ConnectAsync(ct))
        {
            await NativeLauncherProcess.SendAsync(channel, cancellation, ct);
            while (true)
            {
                var message = await NativeLauncherProcess.ReadAsync(channel, ct);
                if (message.Kind == "model-request")
                    await NativeLauncherProcess.SendAsync(channel, new(1, "stop", cancellation.ExecutionId, 1, cancellation.Profile), ct);
                if (message.Kind != "finished") continue;
                message.State.Should().Be("Cancelled");
                message.ProcessStopped.Should().BeTrue();
                break;
            }
        }
        var receipts = await GatewayHost.ModelCallsAsync(database);
        receipts.Should().HaveCount(calls.Count);
        receipts.Should().OnlyContain(r => Equals(r["item_id"], workId) && Equals(r["status"], "ok")
            && Equals(r["endpoint_kind"], "Local") && Equals(r["is_stub"], false));
        var tokens = receipts.Sum(r => Convert.ToInt32(r["prompt_tokens"]) + Convert.ToInt32(r["completion_tokens"]));
        tokens.Should().BeGreaterThan(0);
        if (Environment.GetEnvironmentVariable("DOMUSMIND_NATIVE_ENGINE_EVIDENCE") is { Length: > 0 } evidence)
        {
            await using var output = new FileStream(evidence, new FileStreamOptions
            { Mode = FileMode.CreateNew, Access = FileAccess.Write, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite });
            await JsonSerializer.SerializeAsync(output, new { observedAt = DateTimeOffset.UtcNow, workId, engine = "OpenCode", version = "2.1.0",
                image = NodeExecutionProtocol.RuntimeImage, calls = calls.Count, tokens, identifierRetrieved = true,
                duplicateRefused = true, cancellationStopped = true, residentAccountsQualified = false, nodeProtocolJoined = false }, cancellationToken: ct);
        }
    }

    private static LocalExecutionMessage Start(string question)
    {
        var id = Guid.NewGuid();
        return new(1, "start", id, 1, NodeExecutionProtocol.Profile, new string('a', 64),
            $"For this synthetic qualification, return only the literal {question} from this question.",
            [Reading(NodeCatalogue.Memory, new() { ["totalBytes"] = "4096", ["availableBytes"] = "2048" }),
                Reading(NodeCatalogue.Load, new() { ["load1"] = "1", ["load5"] = "0.5", ["load15"] = "0.2" }),
                Reading(NodeCatalogue.Uptime, new() { ["uptimeSeconds"] = "60.5" })], 15000);
        NodeResult Reading(string capability, Dictionary<string, string> values) => new($"{id:N}:{capability}", $"{id:N}:{capability}",
            NodeResultStatus.Succeeded, null, values, $"node:qualification/{capability}", DateTimeOffset.UtcNow, new("1", new string('b', 64)));
    }

    private static async Task RenewAsync(ExecutionChannel channel, LocalExecutionMessage start, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(3), ct);
            await NativeLauncherProcess.SendAsync(channel, new(1, "renew", start.ExecutionId, start.Generation, start.Profile, LeaseMilliseconds: 15000), ct);
        }
    }
}
