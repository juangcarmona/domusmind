using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;

namespace DomusMind.Api.Tests.Operation;

public sealed class SuricataRuntimeTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task Node_entry_point_supplies_real_kernel_readings_to_the_agents_host_over_mutual_TLS()
    {
        var upstream = new FakeUpstream(async (request, ct) => {
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var hasRead = body.RootElement.GetProperty("messages").EnumerateArray().Any(message => message.GetProperty("role").GetString() == "tool");
            if (hasRead)
            {
                var tool = body.RootElement.GetProperty("messages").EnumerateArray().Last(message => message.GetProperty("role").GetString() == "tool");
                var reply = JsonNode.Parse(FakeUpstream.ChatAnswer("", "suricata-script"))!;
                var text = tool.GetProperty("content").GetString()!;
                using var result = JsonDocument.Parse(text);
                reply["choices"]![0]!["message"]!["content"] = result.RootElement.ValueKind == JsonValueKind.String
                    ? result.RootElement.GetString() : text;
                return FakeUpstream.Json(HttpStatusCode.OK, reply.ToJsonString());
            }
            return FakeUpstream.Json(HttpStatusCode.OK, """{"id":"read-1","object":"chat.completion","model":"suricata-script","choices":[{"index":0,"message":{"role":"assistant","content":null,"tool_calls":[{"id":"node-read","type":"function","function":{"name":"read_node","arguments":"{}"}}]},"finish_reason":"tool_calls"}]}""");
        });
        await using var runtime = await SuricataRuntime.StartAsync(database,
            new("scripted", "http://scripted.test/v1", ["suricata-script"], IsStub: true), upstream);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        var answer = await runtime.AskAsync("Read the configured node's memory, load and uptime.", timeout.Token);
        answer.Status.Should().Be("completed", answer.OutcomeCode);
        var shown = JsonSerializer.Deserialize<NodeDiagnosisResponse>(answer.Answer!)!;
        shown.Node.Should().Be(runtime.NodeName);
        shown.Readings.Should().HaveCount(3).And.OnlyContain(r => r.Source != null && r.ObservedAt != null);
        var evidence = await runtime.EvidenceAsync(answer.Id, timeout.Token);
        evidence.Requests.Should().Be(3);
        evidence.ReadOnly.Should().BeTrue();
        evidence.Stub.Should().BeTrue();
        evidence.ModelCalls.Should().Be(2);
        evidence.Readings.Select(r => r.Capability).Should().BeEquivalentTo(["memory", "load", "uptime"]);
        evidence.Readings.Should().OnlyContain(r => r.Status == "Succeeded" && r.PolicyVersion == "657-readonly"
            && r.Source.StartsWith("node:" + runtime.NodeName + "/") && r.ObservedAt >= runtime.StartedAt);
        foreach (var reading in evidence.Readings)
            JsonDocument.Parse(reading.Values).RootElement.EnumerateObject().Should().NotBeEmpty();
    }
}
