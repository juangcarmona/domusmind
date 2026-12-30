using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;
using FluentAssertions;
using Npgsql;

namespace DomusMind.Agents.Host.Tests;

/// <summary>
/// One household request goes core, queue, agents host, model gateway, stub and back (ADR-0017, ADR-0018, ADR-0022,
/// ADR-0028). Each test uses the real PostgreSQL queue, the real agents host and the real stub; only the network is in memory.
/// </summary>
public sealed class RoundTripTests(AgentApiDatabase coreDatabase, AgentsDatabase agentsDatabase)
    : IClassFixture<AgentApiDatabase>, IClassFixture<AgentsDatabase>
{
    [Fact]
    public async Task A_request_is_answered_by_the_stub_and_says_so()
    {
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase);
        var id = await trip.Core.PostRequestAsync(trip.Member, "Which bins go out on Thursday?");
        await trip.StartHostAsync();

        var answer = await trip.WaitForStatusAsync(id, "completed");

        answer.GetProperty("answeredBy").GetProperty("kind").GetString().Should().Be(AnsweredByKinds.Stub);
        answer.GetProperty("answeredBy").GetProperty("endpoint").GetString().Should().Be("dev-stub");
        answer.GetProperty("answer").GetString().Should().StartWith("STUB: ");
        var calls = await GatewayHost.ModelCallsAsync(coreDatabase);
        calls.Should().ContainSingle().Which["endpoint_name"].Should().Be("dev-stub");
    }

    [Fact]
    public async Task A_resumed_conversation_supplies_only_earlier_member_questions_to_the_local_model()
    {
        var upstream = FakeUpstream.Answering("Prior model output must not be replayed", "dev-stub-1");
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase, new RoundTripOptions(Upstream: upstream));
        using var first = await trip.Core.Client.SendAsync(trip.Core.AsMember(HttpMethod.Post, "/api/agent-requests",
            trip.Member, new { text = "Where is the kitchen thermometer?" }));
        var receipt = await first.Content.ReadFromJsonAsync<JsonElement>();
        var conversationId = receipt.GetProperty("conversationId").GetGuid();
        await trip.StartHostAsync();
        await trip.WaitForStatusAsync(receipt.GetProperty("id").GetGuid(), "completed");

        using var second = await trip.Core.Client.SendAsync(trip.Core.AsMember(HttpMethod.Post, "/api/agent-requests",
            trip.Member, new { conversationId, text = "Could you tell me more about it?" }));
        var followUp = await second.Content.ReadFromJsonAsync<JsonElement>();
        await trip.WaitForStatusAsync(followUp.GetProperty("id").GetGuid(), "completed");

        upstream.Calls.Should().HaveCount(2);
        upstream.Calls[1].Body.Should().Contain("currentRequest").And.Contain("earlierQuestions")
            .And.Contain("Where is the kitchen thermometer").And.Contain("Could you tell me more")
            .And.NotContain("Prior model output must not be replayed").And.NotContain(conversationId.ToString());
    }

    [Fact]
    public async Task The_host_keeps_a_run_record_without_any_text()
    {
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase);
        var id = await trip.Core.PostRequestAsync(trip.Member, "Plan a quiet Sunday");
        await trip.StartHostAsync();
        await trip.WaitForStatusAsync(id, "completed");

        // The core status and the host run record are committed separately.
        await WaitForRunAsync(id, "completed");
        var runs = await agentsDatabase.RunsAsync();

        var run = runs.Should().ContainSingle(r => (Guid)r["item_id"]! == id).Subject;
        run["status"].Should().Be("completed");
        run["agent"].Should().Be("owl");
        run["model"].Should().Be("dev-stub-1");
        ((int)run["prompt_tokens"]!).Should().BeGreaterThan(0);
        run["finished_at"].Should().NotBeNull();
    }

    [Fact]
    public async Task When_the_gateway_is_down_the_request_fails_as_model_unavailable_inside_its_deadline()
    {
        var down = new FakeUpstream((_, _) => throw new HttpRequestException("Connection refused"));
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase, new RoundTripOptions(Upstream: down));
        var id = await trip.Core.PostRequestAsync(trip.Member, "What is for dinner?");
        var clock = Stopwatch.StartNew();
        await trip.StartHostAsync();

        var answer = await trip.WaitForStatusAsync(id, "failed");

        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(60), "the request deadline is 90 seconds");
        answer.GetProperty("outcomeCode").GetString().Should().Be(AgentOutcomeCodes.ModelUnavailable);
        answer.GetProperty("answer").ValueKind.Should().Be(JsonValueKind.Null);
        await using var connection = new NpgsqlConnection(coreDatabase.ConnectionString);
        await connection.OpenAsync();
        await using var attempts = new NpgsqlCommand("SELECT attempts FROM platform.work_items WHERE id = @id", connection);
        attempts.Parameters.AddWithValue("id", id);
        ((int)(await attempts.ExecuteScalarAsync())!).Should().Be(2, "a retryable failure is tried again once (max_attempts 2)");
    }

    [Fact]
    public async Task A_long_answer_is_shortened_on_purpose_and_the_request_completes()
    {
        var long_ = new FakeUpstream((_, _) => Task.FromResult(FakeUpstream.Json(
            System.Net.HttpStatusCode.OK, FakeUpstream.ChatAnswer(new string('a', AgentLimits.MaxAnswerLength + 5000), "dev-stub-1"))));
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase, new RoundTripOptions(Upstream: long_));
        var id = await trip.Core.PostRequestAsync(trip.Member, "Tell me everything about the garden");
        await trip.StartHostAsync();

        var answer = await trip.WaitForStatusAsync(id, "completed");

        var text = answer.GetProperty("answer").GetString()!;
        text.Length.Should().Be(AgentLimits.MaxAnswerLength);
        text.Should().EndWith("...");
        (await WaitForRunAsync(id, "completed"))["finished_at"].Should().NotBeNull();
    }

    [Fact]
    public async Task A_model_the_core_does_not_allow_fails_as_no_allowed_endpoint_and_is_not_retried()
    {
        var endpoint = new EndpointSetting("dev-stub", "http://stub.test/v1", ["another-model"], IsStub: true, ApiKey: RoundTrip.StubApiKey);
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase, new RoundTripOptions(Endpoint: endpoint));
        var id = await trip.Core.PostRequestAsync(trip.Member, "What is for dinner?");
        await trip.StartHostAsync();

        var answer = await trip.WaitForStatusAsync(id, "failed");

        answer.GetProperty("outcomeCode").GetString().Should().Be(AgentOutcomeCodes.NoAllowedEndpoint);
        (await WaitForRunAsync(id, "failed"))["finished_at"].Should().NotBeNull();
    }

    [Fact]
    public async Task A_503_that_is_not_the_gateway_is_model_unavailable_and_retried()
    {
        var proxy = new Func<HttpRequestMessage, HttpResponseMessage?>(request =>
            request.RequestUri!.AbsolutePath.EndsWith("/v1/chat/completions", StringComparison.Ordinal)
                ? new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable) { Content = new StringContent("upstream overloaded") }
                : null);
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase, new RoundTripOptions(CoreFilter: proxy));
        var id = await trip.Core.PostRequestAsync(trip.Member, "What is for dinner?");
        await trip.StartHostAsync();

        var answer = await trip.WaitForStatusAsync(id, "failed");

        answer.GetProperty("outcomeCode").GetString().Should().Be(AgentOutcomeCodes.ModelUnavailable);
    }

    [Fact]
    public async Task A_completion_the_core_refuses_ends_the_run_row_and_the_item_with_a_visible_code()
    {
        var refusing = new Func<HttpRequestMessage, HttpResponseMessage?>(request =>
            request.RequestUri!.AbsolutePath.EndsWith("/complete", StringComparison.Ordinal)
                ? new HttpResponseMessage(System.Net.HttpStatusCode.BadRequest)
                : null);
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase, new RoundTripOptions(CoreFilter: refusing));
        var id = await trip.Core.PostRequestAsync(trip.Member, "Plan a quiet Sunday");
        await trip.StartHostAsync();

        var answer = await trip.WaitForStatusAsync(id, "failed");

        answer.GetProperty("outcomeCode").GetString().Should().Be(AgentOutcomeCodes.AgentsUnavailable);
        (await WaitForRunAsync(id, "failed"))["finished_at"].Should().NotBeNull();
    }

    [Fact]
    public async Task An_agent_without_a_skill_file_ends_the_run_row_and_the_item_with_a_visible_code()
    {
        var emptySkills = Directory.CreateTempSubdirectory("no-skills-").FullName;
        // Its own database: the shared one already holds the seeded skills of the other tests.
        var emptyDatabase = new AgentsDatabase();
        await emptyDatabase.InitializeAsync();
        try
        {
            await using var trip = await RoundTrip.StartAsync(coreDatabase, emptyDatabase, new RoundTripOptions(SkillsRoot: emptySkills));
            var id = await trip.Core.PostRequestAsync(trip.Member, "Plan a quiet Sunday");
            await trip.StartHostAsync();

            var answer = await trip.WaitForStatusAsync(id, "failed");

            answer.GetProperty("outcomeCode").GetString().Should().Be(AgentOutcomeCodes.AgentsUnavailable);
            await WaitForRunAsync(id, "failed", emptyDatabase);
            var runs = await emptyDatabase.RunsAsync();
            runs.Should().ContainSingle(r => (Guid)r["item_id"]! == id && (string)r["status"]! == "failed").Which["finished_at"].Should().NotBeNull();
        }
        finally
        {
            await emptyDatabase.DisposeAsync();
            Directory.Delete(emptySkills, true);
        }
    }

    [Fact]
    public async Task With_no_host_the_request_expires_as_agents_unavailable()
    {
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase, new RoundTripOptions(RequestDeadline: TimeSpan.FromSeconds(2)));
        var id = await trip.Core.PostRequestAsync(trip.Member, "Is anyone there?");

        var answer = await trip.WaitForStatusAsync(id, "expired", TimeSpan.FromSeconds(20));

        answer.GetProperty("outcomeCode").GetString().Should().Be(AgentOutcomeCodes.AgentsUnavailable);
    }

    [Fact]
    public async Task A_stale_lease_seen_by_the_heartbeat_cancels_the_run_and_nothing_is_reported()
    {
        var gate = new GatedHandler();
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase, new RoundTripOptions(Upstream: gate));
        var id = await trip.Core.PostRequestAsync(trip.Member, "Remind me about the dentist");
        await trip.StartHostAsync();
        await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(20));

        await using (var connection = new NpgsqlConnection(coreDatabase.ConnectionString))
        {
            await connection.OpenAsync();
            await using var steal = new NpgsqlCommand("UPDATE platform.work_items SET lease_generation = lease_generation + 1 WHERE id = @id", connection);
            steal.Parameters.AddWithValue("id", id);
            (await steal.ExecuteNonQueryAsync()).Should().Be(1);
        }

        try
        {
            await gate.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(20));
        }
        finally
        {
            gate.Release.TrySetResult();
        }

        var runs = await WaitForRunAsync(id, "lease_lost");
        runs["finished_at"].Should().NotBeNull();
        var item = await trip.WaitForAsync(id, r => r.GetProperty("status").GetString() != "queued");
        item.GetProperty("status").GetString().Should().Be("claimed", "the host reports nothing after losing the lease");
    }

    [Fact]
    public async Task The_request_text_is_in_no_agents_table_no_host_log_and_no_trace()
    {
        var marker = $"marker-{Guid.NewGuid():N}";
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase);
        var id = await trip.Core.PostRequestAsync(trip.Member, $"Please remember {marker}");
        await trip.StartHostAsync();
        var answer = await trip.WaitForStatusAsync(id, "completed");

        var tables = await agentsDatabase.DumpAsync();

        tables.Should().Contain("runs", "the dump must really cover the agents tables");
        tables.Should().NotContain(marker).And.NotContain(answer.GetProperty("answer").GetString()!);
        trip.HostLogs.Entries.Should().NotBeEmpty("the capture must be live");
        trip.HostLogs.AllText().Should().NotContain(marker).And.NotContain(answer.GetProperty("answer").GetString()!);
        trip.Activities.AllText().Should().Contain("chat", "the model call must have produced a span").And.NotContain(marker);
    }

    [Fact]
    public async Task A_delegated_part_is_claimed_by_the_host_like_any_other_work_and_its_answer_is_readable_by_its_parent()
    {
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase);
        var rootId = await trip.Core.PostRequestAsync(trip.Member, "What do we know about the boiler?");
        var root = (await trip.Core.ClaimAsync())!;
        var delegated = await trip.Core.Client.SendAsync(trip.Core.WithBearer(HttpMethod.Post, $"/api/agent/work/{rootId}/delegate", root.WorkToken,
            new DelegateWorkRequest("beaver", "Find the boiler service contract.", "boiler", null)));
        delegated.EnsureSuccessStatusCode();
        await trip.StartHostAsync();

        ChildResultResponse? part = null;
        var until = DateTime.UtcNow + RoundTrip.Patience;
        while (DateTime.UtcNow < until && part?.Status != ContributionStatuses.Completed)
        {
            var read = await trip.Core.Client.SendAsync(trip.Core.WithBearer(HttpMethod.Get, $"/api/agent/work/{rootId}/delegations/boiler", root.WorkToken));
            read.EnsureSuccessStatusCode();
            part = await read.Content.ReadFromJsonAsync<ChildResultResponse>();
            await Task.Delay(100);
        }

        part.Should().NotBeNull();
        part!.Status.Should().Be(ContributionStatuses.Completed);
        part.Agent.Should().Be("beaver");
        part.Answer.Should().StartWith("STUB: ");
        (await agentsDatabase.RunsAsync()).Should().Contain(r => (string)r["agent"]! == "beaver" && (string)r["status"]! == "completed");
    }

    private async Task<Dictionary<string, object?>> WaitForRunAsync(Guid id, string status, AgentsDatabase? database = null)
    {
        database ??= agentsDatabase;
        var until = DateTime.UtcNow + TimeSpan.FromSeconds(20);
        while (DateTime.UtcNow < until)
        {
            var run = (await database.RunsAsync()).FirstOrDefault(r => (Guid)r["item_id"]! == id && (string)r["status"]! == status);
            if (run is not null) return run;
            await Task.Delay(100);
        }

        throw new TimeoutException($"No run of {id} with status {status}.");
    }

    /// <summary>A model endpoint that holds the call until released and records whether the caller cancelled it.</summary>
    private sealed class GatedHandler : DelegatingHandler
    {
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Entered.TrySetResult();
            try
            {
                await Release.Task.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                Cancelled.TrySetResult();
                throw;
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
