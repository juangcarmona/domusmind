using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.ModelGateway;

public sealed class EngineCoreLiveFactAttribute : FactAttribute
{
    public EngineCoreLiveFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("DOMUSMIND_ENGINE_CORE_LIVE") != "1")
            Skip = "Opt in to the pinned OpenCode/local-core exercise with DOMUSMIND_ENGINE_CORE_LIVE=1.";
    }
}

public sealed class OpenCodeCoreCompatibilitySmoke(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [EngineCoreLiveFact]
    public async Task Isolated_OpenCode_reads_one_synthetic_file_and_every_model_call_is_charged_by_the_real_core()
    {
        if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException("The exercise requires Linux, Docker and a private Unix socket.");
        var endpoint = Environment.GetEnvironmentVariable("DOMUSMIND_REAL_MODEL_ENDPOINT");
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) || !address.IsLoopback)
            throw new InvalidOperationException("Configure an explicit loopback model endpoint.");
        var model = Environment.GetEnvironmentVariable("DOMUSMIND_REAL_MODEL") ?? throw new InvalidOperationException("Model is required.");
        var binary = Environment.GetEnvironmentVariable("DOMUSMIND_OPENCODE_BINARY") ?? throw new InvalidOperationException("Pinned native artifact is required.");
        var image = Environment.GetEnvironmentVariable("DOMUSMIND_ENGINE_IMAGE") ?? throw new InvalidOperationException("Pinned local image ID is required.");
        var node = Guid.NewGuid(); var revision = Guid.NewGuid();
        var settings = EndpointSetting.Section([new("engine-local", endpoint!, [model], ApiKey: "not-needed")], "00:01:00");
        settings["Platform:Suricata:OwnerAccountId"] = AgentApiHost.Operator.ToString();
        settings["Platform:Suricata:NodeId"] = node.ToString();
        settings["Platform:Suricata:Revision"] = revision.ToString();
        settings["Platform:Queue:LeaseDuration"] = "00:03:00";
        settings["Platform:Queue:RequestDeadline"] = "00:03:00";
        settings["Agents:Budget:ModelCalls"] = "4";
        settings["Agents:Budget:Tokens"] = "32000";
        await using var core = await AgentApiHost.StartAsync(database, gateway: true, settings: settings,
            configureServices: services => services.AddSingleton<IOperatorNodeAccess, SyntheticNodeAccess>());
        using var submitted = await core.Client.SendAsync(core.AsMember(HttpMethod.Post, "/api/operator-agents/suricata/requests",
            AgentApiHost.Operator, new NewOperatorQuestion("Synthetic CLI protocol exercise", Guid.NewGuid(), revision)));
        submitted.EnsureSuccessStatusCode();
        var claim = (await core.ClaimAsync())!;
        await using var bridge = await EngineModelBridge.StartAsync(core, claim.WorkToken, model);
        var code = Guid.NewGuid().ToString("N");
        var evidenceFile = Path.Combine(bridge.DirectoryPath, "observation.json");
        await File.WriteAllTextAsync(evidenceFile, JsonSerializer.Serialize(new { qualificationCode = code }));
        File.SetUnixFileMode(evidenceFile, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        using var artifact = File.OpenRead(binary);
        var digest = Convert.ToHexStringLower(await SHA256.HashDataAsync(artifact));
        var manifest = Path.Combine(bridge.DirectoryPath, "manifest.json");
        await File.WriteAllTextAsync(manifest, JsonSerializer.Serialize(new {
            image, engines = new Dictionary<string, object> { ["opencode"] = new { path = binary, version = "2.1.0", sha256 = digest } },
            coreBridge = new { socket = bridge.SocketPath, key = bridge.Key, model, evidenceFile }
        }));
        File.SetUnixFileMode(manifest, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        var evidence = Path.Combine(bridge.DirectoryPath, "result.json");
        var repo = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(repo.FullName, "DomusMind.slnx"))) repo = repo.Parent ?? throw new InvalidOperationException("Repository root not found.");
        var start = new ProcessStartInfo("node") { WorkingDirectory = repo.FullName, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in new[] { "tools/engine-qualification/capture-engine-protocols.mjs", manifest, evidence, "core" }) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync(); var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        process.ExitCode.Should().Be(0, await errors);
        using var result = JsonDocument.Parse(await File.ReadAllTextAsync(evidence));
        var run = result.RootElement.GetProperty("results")[0];
        var calls = await GatewayHost.ModelCallsAsync(database);
        if (Environment.GetEnvironmentVariable("DOMUSMIND_ENGINE_CORE_EVIDENCE") is { Length: > 0 } diagnosticPath)
        {
            await using var diagnostic = new FileStream(diagnosticPath + ".attempt", new FileStreamOptions {
                Mode = FileMode.CreateNew, Access = FileAccess.Write, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite });
            await JsonSerializer.SerializeAsync(diagnostic, new { run, bridgeCalls = bridge.Calls.ToArray(), receipts = calls });
        }
        run.GetProperty("outcome").GetProperty("code").GetInt32().Should().Be(0, await output);
        run.GetProperty("timedOut").GetBoolean().Should().BeFalse();
        run.GetProperty("returnedIdentifiersSha256").EnumerateArray().Select(value => value.GetString()).Should()
            .Contain(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(code))));
        bridge.Calls.Should().HaveCountGreaterThanOrEqualTo(2).And.OnlyContain(call => call.Model == model && !call.Stream);
        bridge.Calls.Should().Contain(call => call.ToolMessages > 0);
        calls.Should().HaveCount(bridge.Calls.Count).And.OnlyContain(call => !(bool)call["is_stub"]! && (string)call["status"]! == "ok"
            && (Guid)call["item_id"]! == claim.Item.Id && (string)call["endpoint_kind"]! == "Local");
        calls.Sum(call => Convert.ToInt64(call["prompt_tokens"]) + Convert.ToInt64(call["completion_tokens"])).Should().BeGreaterThan(0);
        using (var wrongKey = bridge.Client())
        {
            wrongKey.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "wrong-qualification-key");
            using var refused = await wrongKey.PostAsJsonAsync("/chat", new { model, stream = false, messages = new[] { new { role = "user", content = "Refuse this key." } } });
            refused.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }
        using (var fixedModel = bridge.Client())
        {
            using var refused = await fixedModel.PostAsJsonAsync("/chat", new { model = "unselected-model", stream = false, messages = new[] { new { role = "user", content = "No model fallback." } } });
            refused.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
        (await GatewayHost.ModelCallsAsync(database)).Should().HaveCount(calls.Count);
        using var cancelled = await core.Client.SendAsync(core.AsMember(HttpMethod.Post,
            $"/api/operator-agents/suricata/requests/{claim.Item.Id}/cancel", AgentApiHost.Operator));
        cancelled.EnsureSuccessStatusCode();
        using var lateClient = bridge.Client();
        using var late = await lateClient.PostAsJsonAsync("/chat", new { model, stream = false, messages = new[] { new { role = "user", content = "Late call must be refused." } } });
        late.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await GatewayHost.ModelCallsAsync(database)).Should().HaveCount(calls.Count);
        if (Environment.GetEnvironmentVariable("DOMUSMIND_ENGINE_CORE_EVIDENCE") is { Length: > 0 } path)
        {
            await using var receipt = new FileStream(path, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write,
                UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite });
            await JsonSerializer.SerializeAsync(receipt, new { at = DateTimeOffset.UtcNow, model, run,
                modelCalls = calls.Count, tokens = calls.Sum(call => Convert.ToInt64(call["prompt_tokens"]) + Convert.ToInt64(call["completion_tokens"])),
                toolResultReturnedToModel = true, cancelledWorkRefused = true,
                boundary = "Synthetic operator session/node permission and one synthetic file; actual local model/core/CLI with network-none container. No production executor admission." });
        }
    }

    private sealed class SyntheticNodeAccess : IOperatorNodeAccess
    {
        public Task<bool> CanReadAsync(Guid nodeId, CancellationToken ct) => Task.FromResult(true);
        public Task<string?> NameAsync(Guid nodeId, CancellationToken ct) => Task.FromResult<string?>("synthetic-protocol-fixture");
    }
}
