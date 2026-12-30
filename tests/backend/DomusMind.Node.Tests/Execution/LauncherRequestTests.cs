using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;
using System.Text.Json;

namespace DomusMind.Node.Tests.Execution;

public sealed class LauncherRequestTests
{
    internal static LocalExecutionMessage Valid()
    {
        var id = Guid.NewGuid();
        return new(1, "start", id, 1, NodeExecutionProtocol.Profile, new string('a', 64), "Describe the original readings.",
            [Reading(NodeCatalogue.Memory, new() { ["totalBytes"] = "4096", ["availableBytes"] = "2048" }),
                Reading(NodeCatalogue.Load, new() { ["load1"] = "1", ["load5"] = "0.5", ["load15"] = "0.2" }),
                Reading(NodeCatalogue.Uptime, new() { ["uptimeSeconds"] = "60.5" })], 15000);
        NodeResult Reading(string capability, Dictionary<string, string> values) => new($"{id:N}:{capability}", $"{id:N}:{capability}",
            NodeResultStatus.Succeeded, null, values, $"node:qualification/{capability}", DateTimeOffset.UtcNow, new("1", new string('b', 64)));
    }

    [Fact]
    public void The_fixed_profile_accepts_only_the_three_attributable_numeric_readings() => LauncherRequest.CanStart(Valid()).Should().BeTrue();

    [Fact]
    public void Strict_wire_roundtrip_preserves_required_nullable_observation_fields()
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(Valid(), LocalExecutionJson.Default.LocalExecutionMessage);
        var value = JsonSerializer.Deserialize(bytes, LocalExecutionJson.Default.LocalExecutionMessage)!;
        LauncherRequest.CanStart(value).Should().BeTrue();
        value.Evidence.Should().OnlyContain(reading => reading.ReasonCode == null);
    }

    [Fact]
    public void A_failed_worker_result_roundtrips_with_its_required_null_interpretation()
    {
        var result = new LocalEngineResult(false, null, "engine_failed");
        var bytes = JsonSerializer.SerializeToUtf8Bytes(result, LocalExecutionJson.Default.LocalEngineResult);
        JsonSerializer.Deserialize(bytes, LocalExecutionJson.Default.LocalEngineResult).Should().Be(result);
    }

    [Theory]
    [InlineData("generation")]
    [InlineData("profile")]
    [InlineData("digest")]
    [InlineData("lease")]
    [InlineData("body")]
    [InlineData("duplicate")]
    [InlineData("nonfinite")]
    [InlineData("extra-reading")]
    [InlineData("extra-value")]
    public void Unreviewed_authority_or_evidence_is_refused_before_privileged_operations(string mutation)
    {
        var value = Valid();
        value = mutation switch
        {
            "generation" => value with { Generation = 0 },
            "profile" => value with { Profile = "arbitrary-shell" },
            "digest" => value with { SpecificationDigest = "invalid" },
            "lease" => value with { LeaseMilliseconds = 15001 },
            "body" => value with { Body = "/var/run/docker.sock" },
            "duplicate" => value with { Evidence = [value.Evidence![0], value.Evidence[0], value.Evidence[2]] },
            "extra-reading" => value with { Evidence = [.. value.Evidence!, value.Evidence![0]] },
            _ => value
        };
        if (mutation == "nonfinite") value.Evidence![0].Values["totalBytes"] = "NaN";
        if (mutation == "extra-value") value.Evidence![0].Values["host-path"] = "/etc";
        LauncherRequest.CanStart(value).Should().BeFalse();
    }
}
