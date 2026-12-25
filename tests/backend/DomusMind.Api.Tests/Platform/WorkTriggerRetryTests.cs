using System.Net;
using System.Text.Json;
using FluentAssertions;
using static DomusMind.Api.Tests.Platform.TriggerTestSupport;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// An occurrence that could not run is shown to the person responsible with its cause, or the fact that the cause is not known,
/// and is retried once after the current permission is checked again (FR-WORK-TRIGGERS, BR-TRIGGER-IS-NOT-PUBLICATION).
/// </summary>
public sealed class WorkTriggerRetryTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly Guid Alice = AgentApiHost.Alice;
    private static readonly Guid Brian = AgentApiHost.Brian;
    private static readonly DateTimeOffset Morning = new(2027, 1, 15, 6, 0, 0, TimeSpan.Zero);

    private Task<long> Work() => CountAsync(database, "SELECT count(*) FROM platform.work_items WHERE kind = 'trigger-run'");

    /// <summary>A trigger whose first slot was missed: the service woke up two hours after the time.</summary>
    private async Task<(AgentApiHost Host, Guid Trigger, Guid Missed)> MissedAsync(FakeJobSource source)
    {
        var host = await TriggerEngineDriver.StartTriggerHostAsync(database, source, Morning);
        var id = await host.ReadyTriggerAsync(Alice);
        host.Clock!.SetUtcNow(Morning.AddHours(4));
        await host.TickAsync();
        var missed = (await host.OccurrencesAsync(Alice, id)).Single();
        missed.GetProperty("status").GetString().Should().Be("did_not_run");
        return (host, id, missed.GetProperty("id").GetGuid());
    }

    private static async Task<List<JsonElement>> AttentionAsync(AgentApiHost host, Guid user)
    {
        var list = await host.SendAsync(HttpMethod.Get, "/api/platform/triggers/occurrences/needs-attention", user);
        return [.. list.EnumerateArray()];
    }

    [Fact]
    public async Task An_occurrence_that_did_not_run_is_shown_to_its_owner_with_the_cause_marked_unknown()
    {
        var (host, _, missed) = await MissedAsync(new FakeJobSource());
        await using var _h = host;

        var mine = await AttentionAsync(host, Alice);
        var someoneElse = await AttentionAsync(host, Brian);

        mine.Should().ContainSingle().Which.GetProperty("id").GetGuid().Should().Be(missed);
        mine[0].GetProperty("cause").GetString().Should().Be("start_window_passed");
        mine[0].GetProperty("causeKnown").GetBoolean().Should().BeFalse();
        someoneElse.Should().BeEmpty();
    }

    [Fact]
    public async Task Retry_runs_it_once_after_the_checks_and_pressing_it_twice_still_runs_it_once()
    {
        var source = new FakeJobSource();
        var (host, id, missed) = await MissedAsync(source);
        await using var _h = host;

        var first = await host.PostAsync($"/api/platform/triggers/occurrences/{missed}/retry", Alice);
        var second = await host.PostAsync($"/api/platform/triggers/occurrences/{missed}/retry", Alice);

        first.StatusCode.Should().Be(HttpStatusCode.Accepted);
        second.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var firstId = JsonDocument.Parse(await first.Content.ReadAsStringAsync()).RootElement.GetProperty("occurrenceId").GetGuid();
        var secondId = JsonDocument.Parse(await second.Content.ReadAsStringAsync()).RootElement.GetProperty("occurrenceId").GetGuid();
        secondId.Should().Be(firstId);
        var retries = (await host.OccurrencesAsync(Alice, id)).Where(o => o.GetProperty("origin").GetString() == "retry").ToList();
        retries.Should().ContainSingle();
        retries[0].GetProperty("retryOf").GetGuid().Should().Be(missed);
        retries[0].GetProperty("status").GetString().Should().Be("running");
        (await Work()).Should().Be(1);
        source.Reads.Should().Be(1);
        (await AttentionAsync(host, Alice)).Should().BeEmpty();
    }

    [Fact]
    public async Task A_retry_after_a_grant_was_revoked_is_not_allowed_and_runs_nothing()
    {
        var source = new FakeJobSource();
        var (host, id, missed) = await MissedAsync(source);
        await using var _h = host;
        await host.PostAsync($"/api/platform/triggers/{id}/grants", Alice, new { execution = false });

        await host.PostAsync($"/api/platform/triggers/occurrences/{missed}/retry", Alice);

        var retry = (await host.OccurrencesAsync(Alice, id)).Single(o => o.GetProperty("origin").GetString() == "retry");
        retry.GetProperty("result").GetString().Should().Be("not_allowed");
        retry.GetProperty("cause").GetString().Should().Be("execution_not_granted");
        (await Work()).Should().Be(0);
        source.Reads.Should().Be(0);
    }

    [Fact]
    public async Task Only_an_occurrence_that_did_not_run_can_be_retried_and_only_in_its_own_household()
    {
        var source = new FakeJobSource();
        var (host, id, missed) = await MissedAsync(source);
        await using var _h = host;
        await host.PostAsync($"/api/platform/triggers/{id}/runs", Alice);
        var completed = (await host.OccurrencesAsync(Alice, id)).Single(o => o.GetProperty("origin").GetString() == "manual").GetProperty("id").GetGuid();

        var running = await host.PostAsync($"/api/platform/triggers/occurrences/{completed}/retry", Alice);
        var foreign = await host.Client.SendAsync(host.AsOperator(HttpMethod.Post, $"/api/platform/triggers/occurrences/{missed}/retry", AgentApiHost.Carol));
        var unknown = await host.PostAsync($"/api/platform/triggers/occurrences/{Guid.NewGuid()}/retry", Alice);

        running.StatusCode.Should().Be(HttpStatusCode.Conflict);
        foreign.StatusCode.Should().Be(HttpStatusCode.NotFound);
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_failed_agent_run_needs_attention_and_a_retry_runs_it_again_without_using_a_slot()
    {
        var source = new FakeJobSource();
        await using var host = await TriggerEngineDriver.StartTriggerHostAsync(database, source, Morning);
        var id = await host.ReadyTriggerAsync(Alice);
        host.Clock!.SetUtcNow(Morning.AddHours(2).AddMinutes(1));
        await host.TickAsync();
        var claim = (await host.ClaimAsync())!;
        await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{claim.Item.Id}/fail", claim.WorkToken,
            new DomusMind.Agents.Contracts.FailWorkRequest("model_unavailable", false)));
        await host.TickAsync();
        var failed = (await AttentionAsync(host, Alice)).Should().ContainSingle().Subject;
        failed.GetProperty("causeKnown").GetBoolean().Should().BeTrue();

        await host.PostAsync($"/api/platform/triggers/occurrences/{failed.GetProperty("id").GetGuid()}/retry", Alice);
        await host.TickAsync();

        (await Work()).Should().Be(2);
        var all = await host.OccurrencesAsync(Alice, id);
        all.Count(o => o.GetProperty("origin").GetString() == "scheduled").Should().Be(1);
        all.Count(o => o.GetProperty("origin").GetString() == "retry").Should().Be(1);
    }
}
