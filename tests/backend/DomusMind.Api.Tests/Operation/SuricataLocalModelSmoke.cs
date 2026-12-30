using System.Net.Http;
using System.Text.Json;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Explicit plumbing qualification against a local provider; conversational acceptance stays owner-run.</summary>
public sealed class SuricataLocalModelFactAttribute : FactAttribute
{
    public SuricataLocalModelFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("DOMUSMIND_SURICATA_LIVE") != "1")
            Skip = "Set DOMUSMIND_SURICATA_LIVE=1 and the local model endpoint/model for bounded runtime qualification.";
    }
}

public sealed class SuricataLocalModelSmoke(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [SuricataLocalModelFact]
    public async Task Local_model_receives_real_node_observations_through_the_core()
    {
        if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException("This smoke reads Linux /proc through the node entry point.");
        var address = Environment.GetEnvironmentVariable("DOMUSMIND_REAL_MODEL_ENDPOINT");
        if (!Uri.TryCreate(address, UriKind.Absolute, out var endpoint) || !endpoint.IsLoopback)
            throw new InvalidOperationException("This smoke accepts only an explicitly configured loopback model endpoint.");
        var model = Environment.GetEnvironmentVariable("DOMUSMIND_REAL_MODEL")
            ?? throw new InvalidOperationException("The local model name is required.");
        await using var runtime = await SuricataRuntime.StartAsync(database,
            new("local-runtime-qualification", address!, [model],
                ApiKey: Environment.GetEnvironmentVariable("DOMUSMIND_REAL_MODEL_KEY") ?? "not-needed"), new HttpClientHandler());
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var reply = await runtime.AskAsync(
            "Usa read_node para consultar el nodo configurado. Resume brevemente memoria, carga y tiempo de actividad, " +
            "citando la fuente y el momento de las lecturas. No realices cambios.", timeout.Token);
        reply.Status.Should().Be("completed", reply.OutcomeCode);
        reply.Answer.Should().NotBeNullOrWhiteSpace();
        var evidence = await runtime.EvidenceAsync(reply.Id, timeout.Token);
        evidence.Stub.Should().BeFalse();
        evidence.ModelCalls.Should().BeInRange(1, 4);
        evidence.ReadOnly.Should().BeTrue();
        evidence.Requests.Should().Be(3);
        evidence.Readings.Should().HaveCount(3).And.OnlyContain(reading => reading.Status == "Succeeded");
        if (Environment.GetEnvironmentVariable("DOMUSMIND_SURICATA_EVIDENCE") is { Length: > 0 } path)
        {
            await using var output = new FileStream(path, new FileStreamOptions {
                Mode = FileMode.CreateNew, Access = FileAccess.Write,
                UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
            });
            await JsonSerializer.SerializeAsync(output, new {
                physicalHost = Environment.MachineName, runtime.StartedAt, finishedAt = DateTimeOffset.UtcNow,
                model, runtime.NodeName, runtime.NodeId, evidence, reply,
                boundary = "Operator web session is a stand-in; node entry point runs in-process over real mTLS. No resident deployment or OS confinement is claimed."
            }, new JsonSerializerOptions { WriteIndented = true }, timeout.Token);
        }
    }
}
