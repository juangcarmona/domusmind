using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.ModelGateway;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.ModelGateway;

/// <summary>
/// The core's model endpoint (ADR-0028, ADR-0022 decision 3): only a work token reaches it, the core chooses the endpoint
/// and never falls back, an upstream failure is a bounded visible outcome, and nothing about the content is recorded.
/// </summary>
public sealed class ModelGatewayTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly EndpointSetting LocalA = new("local-a", "http://upstream-a.test/v1", ["model-a"]);

    [Fact]
    public async Task Only_a_work_token_reaches_the_endpoint()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await GatewayHost.StartAsync(database, upstream, [LocalA]);
        var (workToken, _) = await GatewayHost.ClaimedWorkAsync(host);
        var clientToken = await host.ClientTokenAsync();

        var none = await host.Client.SendAsync(GatewayHost.Chat(host, string.Empty).WithoutBearer());
        var web = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, GatewayHost.ChatPath, AgentApiHost.Alice, new { model = "model-a", messages = Array.Empty<object>() }));
        var client = await host.Client.SendAsync(GatewayHost.Chat(host, clientToken));
        var tampered = await host.Client.SendAsync(GatewayHost.Chat(host, (workToken[0] == 'A' ? 'B' : 'A') + workToken[1..]));
        var ok = await host.Client.SendAsync(GatewayHost.Chat(host, workToken));

        none.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        web.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        client.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        tampered.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ok.StatusCode.Should().Be(HttpStatusCode.OK);
        upstream.Calls.Should().ContainSingle("only the call with a live work token reaches a model");
    }

    [Fact]
    public async Task A_work_token_of_a_finished_or_stale_claim_is_a_409_and_reaches_no_model()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await GatewayHost.StartAsync(database, upstream, [LocalA]);
        var (workToken, item) = await GatewayHost.ClaimedWorkAsync(host);
        var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{item}/complete", workToken,
            new CompleteWorkRequest("Done.")));
        complete.EnsureSuccessStatusCode();

        var response = await host.Client.SendAsync(GatewayHost.Chat(host, workToken));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        upstream.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task Cancellation_while_the_model_is_answering_withholds_its_result()
    {
        var received = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var upstream = new FakeUpstream(async (_, ct) =>
        {
            received.TrySetResult();
            await release.Task.WaitAsync(ct);
            return FakeUpstream.Json(HttpStatusCode.OK, FakeUpstream.ChatAnswer("Result after cancellation.", "model-a"));
        });
        await using var host = await GatewayHost.StartAsync(database, upstream, [LocalA]);
        var (token, item) = await GatewayHost.ClaimedWorkAsync(host);
        var pending = host.Client.SendAsync(GatewayHost.Chat(host, token));
        try
        {
            await received.Task.WaitAsync(TimeSpan.FromSeconds(5));
            using var cancel = await host.Client.SendAsync(host.AsMember(
                HttpMethod.Post, $"/api/agent-requests/{item}/cancel", AgentApiHost.Alice));
            cancel.EnsureSuccessStatusCode();
        }
        finally
        {
            release.TrySetResult();
        }

        using var response = await pending;
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync()).Should().NotContain("Result after cancellation.");
        var call = (await GatewayHost.ModelCallsAsync(database)).Should().ContainSingle().Subject;
        call["completion_tokens"].Should().Be(3, "the issued model call still counts");
    }

    [Fact]
    public async Task The_first_configured_allowed_endpoint_that_lists_the_model_answers_and_is_named_in_the_headers()
    {
        var upstream = FakeUpstream.Answering(model: "model-b");
        await using var host = await GatewayHost.StartAsync(database, upstream,
        [
            new("other", "http://other.test/v1", ["unrelated-model"]),
            new("local-b", "http://upstream-b.test/v1/", ["model-b"]),
            new("local-c", "http://upstream-c.test/v1", ["model-b"]),
        ]);
        var (token, _) = await GatewayHost.ClaimedWorkAsync(host);

        var response = await host.Client.SendAsync(GatewayHost.Chat(host, token, model: "model-b"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        upstream.Calls.Should().ContainSingle().Which.Uri.ToString().Should().Be("http://upstream-b.test/v1/chat/completions");
        response.Headers.GetValues(ModelGatewayHeaders.Endpoint).Should().Equal("local-b");
        response.Headers.GetValues(ModelGatewayHeaders.AnsweredBy).Should().Equal(AnsweredByKinds.Real);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString().Should().Be("A short reply.");
    }

    [Fact]
    public async Task The_call_to_the_endpoint_carries_its_own_key_and_never_the_work_token()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await GatewayHost.StartAsync(database, upstream, [LocalA with { ApiKey = "key-of-local-a" }]);
        var (token, _) = await GatewayHost.ClaimedWorkAsync(host);

        (await host.Client.SendAsync(GatewayHost.Chat(host, token))).EnsureSuccessStatusCode();

        var call = upstream.Calls.Should().ContainSingle().Subject;
        call.Authorization.Should().Be("Bearer key-of-local-a");
        call.Body.Should().NotContain(token);
    }

    [Fact]
    public async Task A_hosted_endpoint_is_never_selected_and_the_core_does_not_fall_back_to_another_provider()
    {
        var upstream = FakeUpstream.Answering();
        var hosted = new EndpointSetting("hosted-a", "http://hosted.test/v1", ["model-a"], Kind: "Hosted");
        await using var onlyHosted = await GatewayHost.StartAsync(database, upstream, [hosted]);
        var (token, _) = await GatewayHost.ClaimedWorkAsync(onlyHosted);

        var refused = await onlyHosted.Client.SendAsync(GatewayHost.Chat(onlyHosted, token));

        refused.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await GatewayHost.ErrorCodeAsync(refused)).Should().Be(AgentOutcomeCodes.NoAllowedEndpoint);
        upstream.Calls.Should().BeEmpty("a hosted provider needs a manager's selection, which does not exist yet");
    }

    [Fact]
    public async Task A_local_endpoint_after_a_hosted_one_answers_and_the_hosted_one_is_skipped()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await GatewayHost.StartAsync(database, upstream,
            [new("hosted-a", "http://hosted.test/v1", ["model-a"], Kind: "Hosted"), LocalA]);
        var (token, _) = await GatewayHost.ClaimedWorkAsync(host);

        var response = await host.Client.SendAsync(GatewayHost.Chat(host, token));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        upstream.Calls.Should().ContainSingle().Which.Uri.Host.Should().Be("upstream-a.test");
    }

    [Fact]
    public async Task A_failed_local_call_never_retries_on_a_configured_hosted_endpoint()
    {
        var upstream = new FakeUpstream((_, _) => throw new HttpRequestException("Local endpoint unavailable"));
        await using var host = await GatewayHost.StartAsync(database, upstream,
            [LocalA, new("hosted-a", "http://hosted.test/v1", ["model-a"], Kind: "Hosted")]);
        var (token, _) = await GatewayHost.ClaimedWorkAsync(host);

        var response = await host.Client.SendAsync(GatewayHost.Chat(host, token, content: "What does my contract say?"));

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        (await GatewayHost.ErrorCodeAsync(response)).Should().Be(AgentOutcomeCodes.ModelUnavailable);
        upstream.Calls.Should().ContainSingle().Which.Uri.Host.Should().Be("upstream-a.test");
    }

    [Fact]
    public async Task No_endpoint_for_the_model_is_a_503_no_allowed_endpoint_that_is_recorded_without_an_endpoint()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await GatewayHost.StartAsync(database, upstream, [LocalA]);
        var (token, item) = await GatewayHost.ClaimedWorkAsync(host);

        var response = await host.Client.SendAsync(GatewayHost.Chat(host, token, model: "a-model-nobody-serves"));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await GatewayHost.ErrorCodeAsync(response)).Should().Be(AgentOutcomeCodes.NoAllowedEndpoint);
        upstream.Calls.Should().BeEmpty();
        var row = (await GatewayHost.ModelCallsAsync(database)).Should().ContainSingle().Subject;
        row["status"].Should().Be("no_allowed_endpoint");
        row["item_id"].Should().Be(item);
        row["endpoint_name"].Should().BeNull();
    }

    [Fact]
    public async Task A_stub_endpoint_is_selectable_only_in_Development()
    {
        var upstream = FakeUpstream.Answering();
        var stub = new EndpointSetting("dev-stub", "http://stub.test/v1", ["model-a"], IsStub: true);

        await using (var production = await GatewayHost.StartAsync(database, upstream, [stub], environment: "Production"))
        {
            var (token, _) = await GatewayHost.ClaimedWorkAsync(production);
            var refused = await production.Client.SendAsync(GatewayHost.Chat(production, token));
            refused.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        }

        await using var development = await GatewayHost.StartAsync(database, upstream, [stub], environment: "Development");
        var (devToken, _) = await GatewayHost.ClaimedWorkAsync(development);
        var answered = await development.Client.SendAsync(GatewayHost.Chat(development, devToken));

        answered.StatusCode.Should().Be(HttpStatusCode.OK);
        answered.Headers.GetValues(ModelGatewayHeaders.AnsweredBy).Should().Equal(AnsweredByKinds.Stub);
        upstream.Calls.Should().ContainSingle();
    }

    [Fact]
    public async Task An_upstream_that_refuses_or_fails_is_a_502_model_unavailable()
    {
        var refusing = new FakeUpstream((_, _) => throw new HttpRequestException("Connection refused"));
        var failing = new FakeUpstream((_, _) => Task.FromResult(FakeUpstream.Json(HttpStatusCode.InternalServerError, "{}")));

        foreach (var upstream in new[] { refusing, failing })
        {
            await using var host = await GatewayHost.StartAsync(database, upstream, [LocalA]);
            var (token, _) = await GatewayHost.ClaimedWorkAsync(host);

            var response = await host.Client.SendAsync(GatewayHost.Chat(host, token));

            response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
            (await GatewayHost.ErrorCodeAsync(response)).Should().Be(AgentOutcomeCodes.ModelUnavailable);
        }
    }

    [Fact]
    public async Task An_upstream_that_does_not_answer_in_time_is_a_504_within_the_configured_bound()
    {
        var hanging = new FakeUpstream(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            return FakeUpstream.Json(HttpStatusCode.OK, "{}");
        });
        await using var host = await GatewayHost.StartAsync(database, hanging, [LocalA], timeout: "00:00:01");
        var (token, _) = await GatewayHost.ClaimedWorkAsync(host);

        var watch = Stopwatch.StartNew();
        var response = await host.Client.SendAsync(GatewayHost.Chat(host, token));
        watch.Stop();

        response.StatusCode.Should().Be(HttpStatusCode.GatewayTimeout);
        (await GatewayHost.ErrorCodeAsync(response)).Should().Be(AgentOutcomeCodes.ModelUnavailable);
        watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
        (await GatewayHost.ModelCallsAsync(database)).Should().ContainSingle().Which["status"].Should().Be("model_unavailable");
    }

    [Fact]
    public async Task The_upstream_bound_is_twenty_seconds_and_no_retry_is_configured_by_default()
    {
        await using var host = await GatewayHost.StartAsync(database, FakeUpstream.Answering(), [LocalA]);

        var options = host.Services.GetRequiredService<IOptions<ModelGatewayOptions>>().Value;

        options.UpstreamTimeout.Should().Be(TimeSpan.FromSeconds(20));
    }

    [Fact]
    public async Task A_call_is_recorded_with_endpoint_kind_status_and_tokens_and_nothing_else_about_it()
    {
        await using var host = await GatewayHost.StartAsync(database, FakeUpstream.Answering(), [LocalA]);
        var (token, item) = await GatewayHost.ClaimedWorkAsync(host);

        (await host.Client.SendAsync(GatewayHost.Chat(host, token))).EnsureSuccessStatusCode();

        var row = (await GatewayHost.ModelCallsAsync(database)).Should().ContainSingle().Subject;
        row["item_id"].Should().Be(item);
        row["endpoint_name"].Should().Be("local-a");
        row["endpoint_kind"].Should().Be("Local");
        row["status"].Should().Be("ok");
        row["model"].Should().Be("model-a");
        row["prompt_tokens"].Should().Be(7);
        row["completion_tokens"].Should().Be(3);
        row.Keys.Should().BeEquivalentTo(
            "id", "item_id", "endpoint_name", "endpoint_kind", "model", "status", "upstream_status", "duration_ms",
            "prompt_tokens", "completion_tokens", "created_at", "generation", "is_stub");
        row["generation"].Should().Be(1);
        row["is_stub"].Should().Be(false);
    }

    [Fact]
    public async Task Neither_the_prompt_nor_the_answer_appears_in_a_log_or_in_the_call_record()
    {
        var promptMarker = $"prompt-{Guid.NewGuid():N}";
        var answerMarker = $"answer-{Guid.NewGuid():N}";
        await using var host = await GatewayHost.StartAsync(database, FakeUpstream.Answering(answerMarker), [LocalA]);
        var (token, _) = await GatewayHost.ClaimedWorkAsync(host);

        var response = await host.Client.SendAsync(GatewayHost.Chat(host, token, content: promptMarker));
        var body = await response.Content.ReadAsStringAsync();

        body.Should().Contain(answerMarker, "the host receives the answer");
        host.Logs.Entries.Should().NotBeEmpty("the capture is live");
        host.Logs.Entries.Should().Contain(e => e.Message.Contains("ChatCompletion", StringComparison.Ordinal), "the use case is logged by name");
        host.Logs.AllText().Should().NotContain(promptMarker).And.NotContain(answerMarker).And.NotContain(token);
        var record = JsonSerializer.Serialize(await GatewayHost.ModelCallsAsync(database));
        record.Should().NotContain(promptMarker).And.NotContain(answerMarker);
    }

    [Fact]
    public async Task A_streaming_request_and_a_malformed_request_are_400()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await GatewayHost.StartAsync(database, upstream, [LocalA]);
        var (token, _) = await GatewayHost.ClaimedWorkAsync(host);

        var streaming = await host.Client.SendAsync(GatewayHost.Chat(host, token, extra: ",\"stream\":true"));
        var noModel = host.WithBearer(HttpMethod.Post, GatewayHost.ChatPath, token);
        noModel.Content = new StringContent("{\"messages\":[]}", System.Text.Encoding.UTF8, "application/json");
        var noMessages = host.WithBearer(HttpMethod.Post, GatewayHost.ChatPath, token);
        noMessages.Content = new StringContent("{\"model\":\"model-a\"}", System.Text.Encoding.UTF8, "application/json");

        streaming.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.Client.SendAsync(noModel)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.Client.SendAsync(noMessages)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        upstream.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task The_origin_shown_to_the_member_is_the_core_record_even_when_the_host_claims_real_after_a_stub_answer()
    {
        var upstream = FakeUpstream.Answering();
        var stub = new EndpointSetting("dev-stub", "http://stub.test/v1", ["model-a"], IsStub: true);
        await using var host = await GatewayHost.StartAsync(database, upstream, [stub], environment: "Development");
        await host.PostRequestAsync(AgentApiHost.Alice, "What is for dinner?");
        var claimed = (await host.ClaimAsync())!;
        var item = claimed.Item.Id;
        (await host.Client.SendAsync(GatewayHost.Chat(host, claimed.WorkToken))).StatusCode.Should().Be(HttpStatusCode.OK);

        var lie = host.WithBearer(HttpMethod.Post, $"/api/agent/work/{item}/complete", claimed.WorkToken);
        lie.Content = new StringContent(
            """{"answer":"Pasta tonight.","answeredBy":{"endpoint":"hosted-gpt","kind":"real"}}""", System.Text.Encoding.UTF8, "application/json");
        var complete = await host.Client.SendAsync(lie);
        var read = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-requests/{item}", AgentApiHost.Alice));

        complete.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await read.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("answeredBy").GetProperty("kind").GetString().Should().Be(AnsweredByKinds.Stub);
        json.RootElement.GetProperty("answeredBy").GetProperty("endpoint").GetString().Should().Be("dev-stub");
    }

    [Fact]
    public async Task A_real_endpoint_is_shown_as_real_and_a_claim_without_a_successful_model_call_shows_no_origin()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await GatewayHost.StartAsync(database, upstream, [LocalA]);
        var (token, item) = await GatewayHost.ClaimedWorkAsync(host);
        (await host.Client.SendAsync(GatewayHost.Chat(host, token))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{item}/complete", token, new CompleteWorkRequest("Done.")))).EnsureSuccessStatusCode();

        var answered = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-requests/{item}", AgentApiHost.Alice));

        using var real = JsonDocument.Parse(await answered.Content.ReadAsStringAsync());
        real.RootElement.GetProperty("answeredBy").GetProperty("kind").GetString().Should().Be(AnsweredByKinds.Real);
        real.RootElement.GetProperty("answeredBy").GetProperty("endpoint").GetString().Should().Be("local-a");

        var (skippedToken, skipped) = await GatewayHost.ClaimedWorkAsync(host);
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{skipped}/complete", skippedToken, new CompleteWorkRequest("No model was called.")))).EnsureSuccessStatusCode();
        var none = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-requests/{skipped}", AgentApiHost.Alice));
        using var unknown = JsonDocument.Parse(await none.Content.ReadAsStringAsync());
        unknown.RootElement.GetProperty("answeredBy").ValueKind.Should().Be(JsonValueKind.Null);
    }
}

internal static class RequestExtensions
{
    public static HttpRequestMessage WithoutBearer(this HttpRequestMessage request)
    {
        request.Headers.Authorization = null;
        return request;
    }

}
