using System.Diagnostics;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.ModelGateway;

/// <summary>Native relay interoperability only. Parent operator/node permission are stand-ins; the model/accounting are real.</summary>
public sealed class NativeOpenCodeCompatibilitySmoke(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [NativeEngineFact]
    public Task Native_AOT_relay_and_pinned_OpenCode_read_one_file_through_the_actual_core_model_gateway() => RunAsync(false);

    [NativeLauncherFact]
    public Task Native_launcher_guards_one_OpenCode_process_refuses_relaunch_and_confirms_cancellation() => RunAsync(true);

    private async Task RunAsync(bool launcher)
    {
        if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException();
        var endpoint = Environment.GetEnvironmentVariable("DOMUSMIND_REAL_MODEL_ENDPOINT");
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) || !address.IsLoopback)
            throw new InvalidOperationException("An explicit loopback model endpoint is required.");
        var model = Environment.GetEnvironmentVariable("DOMUSMIND_REAL_MODEL") ?? throw new InvalidOperationException("Model is required.");
        var engine = Environment.GetEnvironmentVariable("DOMUSMIND_OPENCODE_BINARY") ?? throw new InvalidOperationException("Native engine is required.");
        var worker = Environment.GetEnvironmentVariable("DOMUSMIND_NATIVE_EXECUTOR") ?? throw new InvalidOperationException("Native worker is required.");
        using (var stream = File.OpenRead(engine))
            Convert.ToHexStringLower(await SHA256.HashDataAsync(stream)).Should().Be(NodeExecutionProtocol.EngineSha256);
        var node = Guid.NewGuid(); var revision = Guid.NewGuid();
        var settings = EndpointSetting.Section([new("native-engine-local", endpoint!, [model], ApiKey: "not-needed")], "00:00:25");
        settings["Platform:Suricata:OwnerAccountId"] = AgentApiHost.Operator.ToString();
        settings["Platform:Suricata:NodeId"] = node.ToString();
        settings["Platform:Suricata:IsolatedRevision"] = revision.ToString();
        settings["Platform:Queue:LeaseDuration"] = "00:03:00";
        settings["Platform:Queue:RequestDeadline"] = "00:03:00";
        settings["Agents:Budget:ModelCalls"] = "4";
        settings["Agents:Budget:Tokens"] = "32000";
        await using var core = await AgentApiHost.StartAsync(database, gateway: true, settings: settings,
            configureServices: services =>
            {
                services.AddSingleton<IOperatorNodeAccess>(new NodeAccess(node));
                services.AddSingleton<IOperatorNodeExecutionAccess, ExecutionAccess>();
            });
        using var submitted = await core.Client.SendAsync(core.AsMember(HttpMethod.Post, "/api/operator-agents/suricata/isolated/requests",
            AgentApiHost.Operator, new NewOperatorQuestion("Synthetic native adapter exercise", Guid.NewGuid(), revision)));
        submitted.EnsureSuccessStatusCode();
        var claim = (await core.ClaimAsync())!;
        if (launcher)
        {
            await NativeLauncherQualification.RunAsync(core, database, claim.WorkToken, claim.Item.Id, model, engine, worker);
            return;
        }
        await using var broker = NativeModelSocket.Start(core, claim.WorkToken, model);
        var code = Guid.NewGuid().ToString("N");
        var file = Path.Combine(broker.DirectoryPath, "observation.json");
        await File.WriteAllTextAsync(file, JsonSerializer.Serialize(new NodeEvidenceBundle(
            $"For this synthetic qualification, return only the literal {code} from this question.", []), LocalExecutionJson.Default.NodeEvidenceBundle));
        File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        var name = "domusmind-660-native-" + Guid.NewGuid().ToString("N");
        string? id = null;
        LocalEngineResult? result = null;
        try
        {
            id = (await DockerAsync(["create", "--name", name, "--label", "codex.task=domusmind-660-native", "--network", "none", "--read-only",
                "--cap-drop", "ALL", "--security-opt", "no-new-privileges", "--user", "10000:10000", "--cpus", "1", "--memory", "1g",
                "--memory-swap", "1g", "--pids-limit", "128", "--log-driver", "none", "--ulimit", "nofile=256:256",
                "--tmpfs", "/home/agent:rw,nosuid,nodev,size=67108864,mode=700,uid=10000,gid=10000",
                "--tmpfs", "/tmp:rw,nosuid,nodev,size=134217728,mode=1777,uid=10000,gid=10000",
                "--env", "DOMUSMIND_MODEL_NONCE=" + broker.Nonce, "--env", "DOMUSMIND_LAUNCHER_UID=" + UnixPeerIdentity.CurrentUserId,
                "--mount", $"type=bind,src={engine},dst=/engine/opencode,readonly",
                "--mount", $"type=bind,src={worker},dst=/engine/worker,readonly",
                "--mount", $"type=bind,src={broker.SocketPath},dst=/engine/model.sock,readonly",
                "--mount", $"type=bind,src={file},dst=/evidence/observation.json,readonly",
                "--workdir", "/evidence", NodeExecutionProtocol.RuntimeImage, "/engine/worker", "relay"], TimeSpan.FromSeconds(20))).Trim();
            var raw = await DockerAsync(["start", "--attach", id], TimeSpan.FromSeconds(75));
            result = JsonSerializer.Deserialize(raw.Trim(), LocalExecutionJson.Default.LocalEngineResult);
            result.Should().NotBeNull();
            result!.Succeeded.Should().BeTrue();
            result.Interpretation.Should().Contain(code);
            broker.Calls.Count.Should().BeInRange(2, 4);
            broker.Calls.First().Body.Should().NotContain(code, "the identifier exists only inside the read-only file");
            broker.Calls.Should().Contain(call => call.ToolMessages > 0);
            var receipts = await GatewayHost.ModelCallsAsync(database);
            receipts.Should().HaveCount(broker.Calls.Count);
            receipts.Should().OnlyContain(r => Equals(r["item_id"], claim.Item.Id) && Equals(r["status"], "ok")
                && Equals(r["endpoint_kind"], "Local") && Equals(r["is_stub"], false));
            receipts.Sum(r => Convert.ToInt32(r["prompt_tokens"]) + Convert.ToInt32(r["completion_tokens"])).Should().BeGreaterThan(0);
            if (Environment.GetEnvironmentVariable("DOMUSMIND_NATIVE_ENGINE_EVIDENCE") is { Length: > 0 } evidence)
            {
                await using var output = new FileStream(evidence, new FileStreamOptions
                {
                    Mode = FileMode.CreateNew, Access = FileAccess.Write, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
                });
                using var workerFile = File.OpenRead(worker);
                await JsonSerializer.SerializeAsync(output, new
                {
                    observedAt = DateTimeOffset.UtcNow, claim.Item.Id, engine = "OpenCode", version = "2.1.0",
                    workerSha256 = Convert.ToHexStringLower(await SHA256.HashDataAsync(workerFile)),
                    calls = broker.Calls.Count, tokens = receipts.Sum(r => Convert.ToInt32(r["prompt_tokens"]) + Convert.ToInt32(r["completion_tokens"])),
                    image = NodeExecutionProtocol.RuntimeImage, identifierRetrieved = true
                });
            }
        }
        catch
        {
            if (Environment.GetEnvironmentVariable("DOMUSMIND_NATIVE_ENGINE_EVIDENCE") is { Length: > 0 } evidence)
            {
                await using var diagnostic = new FileStream(evidence + ".attempt", new FileStreamOptions
                { Mode = FileMode.CreateNew, Access = FileAccess.Write, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite });
                await JsonSerializer.SerializeAsync(diagnostic, new { calls = broker.Calls.Count,
                    toolMessages = broker.Calls.Select(c => c.ToolMessages).ToArray(), statuses = broker.Statuses.ToArray() });
            }
            throw;
        }
        finally
        {
            if (id is not null)
            {
                using var inspect = JsonDocument.Parse(await DockerAsync(["inspect", id], TimeSpan.FromSeconds(10)));
                var container = inspect.RootElement[0];
                container.GetProperty("Config").GetProperty("Labels").GetProperty("codex.task").GetString().Should().Be("domusmind-660-native");
                if (container.GetProperty("State").GetProperty("Running").GetBoolean())
                    await DockerAsync(["kill", id], TimeSpan.FromSeconds(10));
                using var stopped = JsonDocument.Parse(await DockerAsync(["inspect", id], TimeSpan.FromSeconds(10)));
                stopped.RootElement[0].GetProperty("State").GetProperty("Running").GetBoolean().Should().BeFalse();
                await DockerAsync(["rm", "-v", id], TimeSpan.FromSeconds(10));
            }
        }
    }

    private static async Task<string> DockerAsync(string[] arguments, TimeSpan timeout)
    {
        var start = new ProcessStartInfo("docker") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new IOException("Docker did not start.");
        var output = process.StandardOutput.ReadToEndAsync(); var errors = process.StandardError.ReadToEndAsync();
        try { await process.WaitForExitAsync().WaitAsync(timeout); }
        catch { process.Kill(entireProcessTree: true); throw; }
        var text = await output; var error = await errors;
        if (process.ExitCode != 0) throw new InvalidOperationException($"Docker operation failed ({process.ExitCode}): {error[..Math.Min(error.Length, 2000)]}; result: {text[..Math.Min(text.Length, 2000)]}");
        return text;
    }

    private sealed class NodeAccess(Guid node) : IOperatorNodeAccess
    {
        public Task<bool> CanReadAsync(Guid id, CancellationToken ct) => Task.FromResult(id == node);
        public Task<string?> NameAsync(Guid id, CancellationToken ct) => Task.FromResult<string?>(id == node ? "synthetic-native-node" : null);
    }
    private sealed class ExecutionAccess : IOperatorNodeExecutionAccess
    {
        public Task<bool> CanExecuteAsync(Guid id, CancellationToken ct) => Task.FromResult(true);
        public Task<OperatorNodeExecutionState?> ReadAsync(Guid root, Guid owner, CancellationToken ct) => Task.FromResult<OperatorNodeExecutionState?>(null);
    }
    private sealed class NativeEngineFactAttribute : FactAttribute
    {
        public NativeEngineFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("DOMUSMIND_NATIVE_ENGINE_LIVE") != "1") Skip = "Opt in to the native CLI/local-model qualification.";
        }
    }

    private sealed class NativeLauncherFactAttribute : FactAttribute
    {
        public NativeLauncherFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("DOMUSMIND_NATIVE_LAUNCHER_LIVE") != "1") Skip = "Opt in to the guarded native launcher qualification.";
        }
    }
}
