using System.Text.Json;
using System.Text.Json.Nodes;
using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

public sealed class OpenCodeAdapterTests
{
    [Fact]
    public void Configuration_has_one_fixed_provider_no_external_extensions_and_only_the_evidence_read()
    {
        var config = JsonNode.Parse(OpenCodeConfiguration.Create("http://127.0.0.1:12345"))!;
        config["model"]!.GetValue<string>().Should().Be("domusmind/diagnosis");
        ((JsonObject)config["providers"]!).Count.Should().Be(1);
        config["permissions"]!.AsArray().Should().HaveCount(3);
        config["permissions"]![0]!["effect"]!.GetValue<string>().Should().Be("deny");
        config["permissions"]![1]!["resource"]!.GetValue<string>().Should().Be(OpenCodeConfiguration.EvidencePath);
        config["plugins"]!.AsArray().Should().BeEmpty();
        config["mcp"]!.AsObject().Count.Should().Be(0);
    }

    [Fact]
    public void Only_final_public_text_survives_reasoning_tool_output_and_earlier_steps()
    {
        var output = new OpenCodeOutput();
        output.Accept("""{"type":"step_start"}""");
        output.Accept("""{"type":"text","part":{"id":"intro","text":"Earlier introduction"}}""");
        output.Accept("""{"type":"tool_use","part":{"output":"private raw tool output"}}""");
        output.Accept("""{"type":"reasoning","part":{"text":"private reasoning"}}""");
        output.Accept("""{"type":"step_start"}""");
        output.Accept("""{"type":"text","part":{"id":"final","text":"partial"}}""");
        output.Accept("""{"type":"text","part":{"id":"final","text":"Final original-unit diagnosis."}}""");
        output.Accept("""{"type":"step_finish","part":{"reason":"stop","cost":999999}}""");

        output.Finish(0).Should().Be(new LocalEngineResult(true, "Final original-unit diagnosis."));
    }

    [Theory]
    [InlineData("length", 0)]
    [InlineData("tool-calls", 0)]
    [InlineData("stop", 1)]
    public void Truncated_unfinished_or_failed_execution_is_not_a_success(string reason, int exit)
    {
        var output = new OpenCodeOutput();
        output.Accept("""{"type":"text","part":{"text":"Incomplete answer"}}""");
        output.Accept("{\"type\":\"step_finish\",\"part\":{\"reason\":\"" + reason + "\"}}");
        output.Finish(exit).Succeeded.Should().BeFalse();
        output.Finish(exit).Interpretation.Should().BeNull();
    }

    [Fact]
    public void Final_text_after_the_last_tool_step_requires_the_actual_model_stop_receipt()
    {
        var output = new OpenCodeOutput();
        output.Accept("""{"type":"step_finish","part":{"reason":"tool-calls"}}""");
        output.Accept("""{"type":"text","part":{"text":"Final answer after the tool result."}}""");
        output.Finish(0, accountedStop: false).Succeeded.Should().BeFalse();
        output.Finish(0, accountedStop: true).Succeeded.Should().BeTrue();
        ChatCompletionSse.IsTerminalText("""{"choices":[{"finish_reason":"length","message":{"content":"Truncated"}}]}""").Should().BeFalse();
        ChatCompletionSse.IsTerminalText("""{"choices":[{"finish_reason":"stop","message":{"content":"Final"}}]}""").Should().BeTrue();
    }

    [Fact]
    public void Oversized_public_output_and_malformed_events_are_refused()
    {
        var output = new OpenCodeOutput();
        var large = new JsonObject { ["type"] = "text", ["part"] = new JsonObject { ["text"] = new string('x', 16385) } };
        var accept = () => output.Accept(large.ToJsonString());
        accept.Should().Throw<InvalidDataException>();
        var malformed = () => output.Accept("{not json");
        malformed.Should().Throw<JsonException>();
    }

    [Fact]
    public void Buffered_sse_preserves_tool_identity_arguments_finish_and_usage_without_forwarding_reasoning()
    {
        const string completion = """
            {"id":"call","created":1,"model":"local-model","choices":[{"index":0,
             "message":{"role":"assistant","content":null,"reasoning_content":"private reasoning",
             "tool_calls":[{"id":"tool-1","type":"function","function":{"name":"read","arguments":"{\"filePath\":\"/evidence/observation.json\"}"}}]},
             "finish_reason":"tool_calls"}],"usage":{"prompt_tokens":12,"completion_tokens":5}}
            """;
        var sse = ChatCompletionSse.Encode(completion);
        sse.Should().NotContain("private reasoning").And.EndWith("data: [DONE]\n\n");
        var frames = sse.Split("\n\n", StringSplitOptions.RemoveEmptyEntries).Where(line => line != "data: [DONE]")
            .Select(line => JsonNode.Parse(line[6..])!).ToArray();
        frames[0]["choices"]![0]!["delta"]!["tool_calls"]![0]!["id"]!.GetValue<string>().Should().Be("tool-1");
        frames[0]["choices"]![0]!["delta"]!["tool_calls"]![0]!["index"]!.GetValue<int>().Should().Be(0);
        frames[1]["choices"]![0]!["finish_reason"]!.GetValue<string>().Should().Be("tool_calls");
        frames[2]["usage"]!["completion_tokens"]!.GetValue<int>().Should().Be(5);
    }

    [Fact]
    public void Private_launcher_protocol_refuses_a_supplied_host_path_or_executable()
    {
        var parse = () => JsonSerializer.Deserialize("""
            {"version":1,"kind":"start","executionId":"11111111-2222-3333-4444-555555555555","generation":1,
             "profile":"suricata-evidence-v1","path":"/var/run/docker.sock","executable":"/bin/sh"}
            """, LocalExecutionJson.Default.LocalExecutionMessage);
        parse.Should().Throw<JsonException>();
    }
}
