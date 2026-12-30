using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Actual native programs, mTLS and local inference, against one disposable checkout. Root UID and login are stand-ins.</summary>
[SupportedOSPlatform("linux")]
public sealed class RepositoryApplicationLiveSmoke(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [ApplicationLiveFact]
    public async Task Confirmed_native_preparation_and_separate_application_change_one_actual_file_without_an_application_model_call()
    {
        var endpoint = Required("DOMUSMIND_REAL_MODEL_ENDPOINT");
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) || !address.IsLoopback || address.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("An explicit loopback model endpoint is required.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(180)); var ct = timeout.Token;
        await using var target = await ApplicationGitFixture.CreateAsync(ct);
        const string recipe = "import test from 'node:test'; import assert from 'node:assert/strict'; import {value} from '/workspace/src/example.mjs'; test('prepared value',()=>assert.equal(value,2));";
        var source = new RepositorySourceSnapshot(1, Guid.NewGuid(), "example/qualification", 1, target.BaseRevision, "node-test-v1",
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(recipe))), [ApplicationGitFixture.SourcePath],
            [new(ApplicationGitFixture.SourcePath, "export const value = 1;\n")]);
        await using var launcher = await NativeLauncherProcess.StartAsync(Required("DOMUSMIND_OPENCODE_BINARY"), Required("DOMUSMIND_NATIVE_EXECUTOR"),
            ct, source, recipe, new(target.TargetId, target.Revision, target.Root, ApplicationGitFixture.SourcePath, source.RepositoryFullName, source.RepositoryId, target.BaseRevision));
        var diagnosisPolicy = Path.Combine(launcher.Root, "diagnosis-policy.json"); var preparationPolicy = Path.Combine(launcher.Root, "repository-policy.json");
        var applicationPolicy = Path.Combine(launcher.Root, "application-policy.json");
        await File.WriteAllTextAsync(diagnosisPolicy, JsonSerializer.Serialize(new { version = 1, enabled = true, profile = NodeExecutionProtocol.Profile,
            engineVersion = NodeExecutionProtocol.EngineVersion, engineSha256 = NodeExecutionProtocol.EngineSha256 }), ct);
        await File.WriteAllTextAsync(preparationPolicy, JsonSerializer.Serialize(new { version = 1, enabled = true, profile = RepositoryPreparationProtocol.Profile,
            workspaceId = source.WorkspaceId, engineVersion = NodeExecutionProtocol.EngineVersion, engineSha256 = NodeExecutionProtocol.EngineSha256 }), ct);
        await File.WriteAllTextAsync(applicationPolicy, JsonSerializer.Serialize(new { version = 1, enabled = true, profile = RepositoryApplicationProtocol.Profile,
            targetId = target.TargetId, operation = RepositoryApplicationProtocol.Operation }), ct);
        foreach (var path in new[] { diagnosisPolicy, preparationPolicy, applicationPolicy }) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        await using var runtime = await SuricataRuntime.StartAsync(database, new("application-local-runtime", endpoint, [Required("DOMUSMIND_REAL_MODEL")], ApiKey: "not-needed"),
            new HttpClientHandler(), new(diagnosisPolicy, launcher.SocketPath, UnixPeerIdentity.CurrentUserId, preparationPolicy, applicationPolicy), Required("DOMUSMIND_NATIVE_NODE"));
        try
        {
            await runtime.WaitForPreparationAsync(ct);
            var preview = await runtime.ProposePreparationAsync("Change /workspace/src/example.mjs so its exported value equals 2 instead of 1. Read and edit only that file. Do not run shell commands or tests. Briefly describe the change.", Guid.NewGuid(), ct);
            await runtime.ConfirmPreparationAsync(preview, ct); var prepared = await runtime.WaitForPreparedAsync(preview.Id, ct);
            prepared.Status.Should().Be("Succeeded"); prepared.ProcessStopped.Should().BeTrue();
            prepared.Review!.Changes.Should().ContainSingle(); prepared.Review.TestExitCode.Should().Be(0);
            (await File.ReadAllTextAsync(target.FilePath, ct)).Should().Be("export const value = 1;\n");
            await runtime.WaitForApplicationAsync(ct);
            var application = await runtime.ProposeApplicationAsync(prepared, ct); application.Confirmed.Should().BeFalse();
            application.Scope.ArtifactSha256.Should().Be(prepared.Review.ArtifactSha256);
            (await runtime.ReadApplicationAsync(application.Id, ct)).ExecutionId.Should().BeNull();
            (await File.ReadAllTextAsync(target.FilePath, ct)).Should().Be("export const value = 1;\n");
            var accepted = await runtime.ConfirmApplicationAsync(application, ct);
            var applied = await runtime.WaitForAppliedAsync(application.Id, ct);
            Console.WriteLine("Application outcome: " + applied.Status + "; stopped=" + applied.ProcessStopped + "; observed=" + applied.Observation?.Outcome + "; execution=" + applied.ExecutionId);
            if (applied.Status != "Succeeded")
            {
                await using var diagnostic = runtime.Core.Services.CreateAsyncScope();
                var operation = diagnostic.ServiceProvider.GetRequiredService<OperationDbContext>();
                Console.WriteLine("Application execution metadata: " + JsonSerializer.Serialize(await operation.Executions.AsNoTracking()
                    .Select(e => new { e.ProfileId, e.State, e.Generation, e.CreatedAt, e.NotAfter, e.LastSequence, e.ProcessStopped }).ToArrayAsync(ct)));
                Console.WriteLine("Application availability metadata: " + JsonSerializer.Serialize(await operation.Nodes.AsNoTracking()
                    .Select(n => new { n.ApplicationReady, n.ApplicationSeenAt, n.RepositoryReady }).ToArrayAsync(ct)));
            }
            applied.Status.Should().Be("Succeeded"); applied.ProcessStopped.Should().BeTrue(); applied.Observation!.Outcome.Should().Be("applied");
            (await File.ReadAllTextAsync(target.FilePath, ct)).Should().Be(application.Scope.After);
            (await File.ReadAllTextAsync(Path.Combine(target.Root, ".git", "HEAD"), ct)).Should().Be(target.BaseRevision + "\n");
            (await target.GitAsync(["status", "--porcelain", "--untracked-files=all"], ct)).Trim().Should().Be("M src/example.mjs");
            (await runtime.ConfirmApplicationAsync(application, ct)).Should().Be(accepted);
            var calls = await GatewayHost.ModelCallsAsync(database);
            calls.Where(r => Equals(r["item_id"], accepted.RootWorkId)).Should().BeEmpty("application has no model authority");
            var preparationCalls = calls.Where(r => Equals(r["item_id"], prepared.Preview.RootWorkId)).ToArray();
            preparationCalls.Length.Should().BeInRange(2, 8);
            preparationCalls.Should().OnlyContain(r => Equals(r["status"], "ok") && Equals(r["endpoint_kind"], "Local") && Equals(r["is_stub"], false));
            var metadata = Environment.GetEnvironmentVariable("DOMUSMIND_APPLICATION_EVIDENCE");
            if (metadata is not null)
            {
                await File.WriteAllTextAsync(metadata, JsonSerializer.Serialize(new { applied.Status, applied.ProcessStopped, applied.ExecutionId,
                    artifact = prepared.Review.ArtifactSha256, application.Scope.BeforeSha256, application.Scope.AfterSha256,
                    applied.Observation, preparationCalls = preparationCalls.Length, applicationCalls = 0, target.BaseRevision, source.RepositoryFullName,
                    fixture = "disposable checkout; synthetic operator login and administrator UID; no resident installation" }), ct);
                File.SetUnixFileMode(metadata, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }
        finally
        {
            try { await runtime.KillNodeAsync(); } catch (InvalidOperationException) { }
            Console.WriteLine("Native application metadata: " + runtime.NativeNodeMetadata);
        }
    }
    private static string Required(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : throw new InvalidOperationException(name + " is required.");
    private sealed class ApplicationLiveFactAttribute : FactAttribute
    {
        public ApplicationLiveFactAttribute() { if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("DOMUSMIND_APPLICATION_LIVE") != "1") Skip = "Opt in to native artifact application in a disposable checkout."; }
    }
}
