using System.Net;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using FluentAssertions;
using static DomusMind.Api.Tests.Platform.TriggerTestSupport;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// What an occurrence does with its source and its grants (BR-TRIGGER-IS-NOT-PUBLICATION, BR-AGENT-WORK-IS-GRANTED):
/// "nothing new", "source unavailable" and "not allowed" are different results, no model is called without news, and the
/// agent run has no household tools.
/// </summary>
public sealed class WorkTriggerSourceTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly Guid Alice = AgentApiHost.Alice;
    private static readonly DateTimeOffset Morning = new(2027, 1, 15, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Due = Morning.AddHours(2).AddMinutes(1);

    private Task<long> Work() => CountAsync(database, "SELECT count(*) FROM platform.work_items WHERE kind = 'trigger-run'");

    private async Task<(AgentApiHost Host, Guid Trigger)> RunSlotAsync(FakeJobSource source, bool sourceGrant = true, bool executionGrant = true)
    {
        var host = await TriggerEngineDriver.StartTriggerHostAsync(database, source, Morning);
        var id = await host.CreateAsync(Alice);
        await host.PostAsync($"/api/platform/triggers/{id}/grants", Alice, new { source = sourceGrant, execution = executionGrant });
        await host.PostAsync($"/api/platform/triggers/{id}/enable", Alice);
        host.Clock!.SetUtcNow(Due);
        await host.TickAsync();
        return (host, id);
    }

    private static JsonElement Only(List<JsonElement> occurrences) => occurrences.Should().ContainSingle().Subject;

    [Fact]
    public async Task A_source_with_news_queues_one_run_with_no_tools_local_routing_and_the_source_text_as_input()
    {
        var source = new FakeJobSource();
        var (host, _) = await RunSlotAsync(source);
        await using var _h = host;

        var claim = await host.ClaimAsync();

        claim.Should().NotBeNull();
        claim!.Item.Kind.Should().Be("trigger-run");
        claim.AllowedTools.Should().BeEmpty();
        JsonDocument.Parse(claim.Item.Input).RootElement.GetProperty("text").GetString().Should().Contain("Dentist for the children");
        (await CountAsync(database, "SELECT count(*) FROM platform.work_items WHERE kind = 'trigger-run' AND routing = 'local_only' AND requester IS NULL")).Should().Be(1);
    }

    [Fact]
    public async Task A_trigger_run_cannot_use_a_typed_tool_route()
    {
        var source = new FakeJobSource();
        var (host, _) = await RunSlotAsync(source);
        await using var _h = host;
        var claim = (await host.ClaimAsync())!;

        var delegation = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{claim.Item.Id}/delegate", claim.WorkToken,
            new DelegateWorkRequest("beaver", "What do we know?", "k1", null)));

        delegation.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_completed_run_stores_the_draft_and_moves_the_summarised_version_so_the_next_day_has_nothing_new()
    {
        var source = new FakeJobSource();
        var (host, id) = await RunSlotAsync(source);
        await using var _h = host;

        await host.AnswerNextAsync("The dentist visit moved to Monday.");
        await host.TickAsync();

        var first = Only(await host.OccurrencesAsync(Alice, id));
        first.GetProperty("status").GetString().Should().Be("completed");
        first.GetProperty("result").GetString().Should().Be("summarised");
        first.GetProperty("draft").GetString().Should().Be("The dentist visit moved to Monday.");
        first.GetProperty("delivery").GetString().Should().Be("none");

        host.Clock!.SetUtcNow(Due.AddDays(1));
        await host.TickAsync();

        var days = await host.OccurrencesAsync(Alice, id);
        days.Should().HaveCount(2);
        var second = days.Single(o => o.GetProperty("localDate").GetString() == "2027-01-16");
        second.GetProperty("result").GetString().Should().Be("nothing_new");
        second.GetProperty("status").GetString().Should().Be("completed");
        (await Work()).Should().Be(1);
    }

    [Fact]
    public async Task Source_unavailable_not_allowed_and_nothing_new_are_three_different_results_and_call_no_model()
    {
        var unavailable = new FakeJobSource { Reading = JobSourceReading.Unavailable };
        var broken = new FakeJobSource { Failure = new InvalidOperationException("calendar offline") };
        var refused = new FakeJobSource { Reading = JobSourceReading.NotAllowed };

        var results = new List<string?>();
        foreach (var source in new[] { unavailable, broken, refused })
        {
            var (host, id) = await RunSlotAsync(source);
            await using var _h = host;
            results.Add(Only(await host.OccurrencesAsync(Alice, id)).GetProperty("result").GetString());
        }

        results.Should().Equal("source_unavailable", "source_unavailable", "not_allowed");
        (await Work()).Should().Be(0);
    }

    [Theory]
    [InlineData(false, true, "source_not_granted")]
    [InlineData(true, false, "execution_not_granted")]
    public async Task A_missing_grant_is_not_allowed_and_the_source_is_never_read(bool sourceGrant, bool executionGrant, string cause)
    {
        var source = new FakeJobSource();
        var (host, id) = await RunSlotAsync(source, sourceGrant, executionGrant);
        await using var _h = host;

        var occurrence = Only(await host.OccurrencesAsync(Alice, id));

        occurrence.GetProperty("result").GetString().Should().Be("not_allowed");
        occurrence.GetProperty("cause").GetString().Should().Be(cause);
        source.Reads.Should().Be(0);
        (await Work()).Should().Be(0);
    }

    [Fact]
    public async Task Revoking_the_execution_grant_while_the_run_is_active_withholds_the_draft()
    {
        var source = new FakeJobSource();
        var (host, id) = await RunSlotAsync(source);
        await using var _h = host;
        await host.PostAsync($"/api/platform/triggers/{id}/grants", Alice, new { execution = false });

        await host.AnswerNextAsync("A summary nobody may see now.");
        await host.TickAsync();

        var occurrence = Only(await host.OccurrencesAsync(Alice, id));
        occurrence.GetProperty("result").GetString().Should().Be("not_allowed");
        occurrence.GetProperty("cause").GetString().Should().Be("grant_revoked");
        occurrence.GetProperty("draft").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task A_failed_run_did_not_run_with_the_queue_code_as_its_cause_and_keeps_the_source_version_unconsumed()
    {
        var source = new FakeJobSource();
        var (host, id) = await RunSlotAsync(source);
        await using var _h = host;
        var claim = (await host.ClaimAsync())!;
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{claim.Item.Id}/fail", claim.WorkToken,
            new FailWorkRequest(AgentOutcomeCodes.ModelUnavailable, false)))).EnsureSuccessStatusCode();

        await host.TickAsync();
        host.Clock!.SetUtcNow(Due.AddDays(1));
        await host.TickAsync();

        var days = await host.OccurrencesAsync(Alice, id);
        var first = days.Single(o => o.GetProperty("localDate").GetString() == "2027-01-15");
        first.GetProperty("status").GetString().Should().Be("did_not_run");
        first.GetProperty("cause").GetString().Should().Be("model_unavailable");
        days.Single(o => o.GetProperty("localDate").GetString() == "2027-01-16").GetProperty("status").GetString().Should().Be("running");
    }

    [Fact]
    public async Task Revoking_the_source_grant_while_the_source_is_being_read_stops_the_run()
    {
        var source = new FakeJobSource();
        await using var host = await TriggerEngineDriver.StartTriggerHostAsync(database, source, Morning);
        var id = await host.ReadyTriggerAsync(Alice);
        source.DuringRead = async () => await host.PostAsync($"/api/platform/triggers/{id}/grants", Alice, new { source = false });
        host.Clock!.SetUtcNow(Due);

        await host.TickAsync();

        var occurrence = Only(await host.OccurrencesAsync(Alice, id));
        occurrence.GetProperty("result").GetString().Should().Be("not_allowed");
        occurrence.GetProperty("cause").GetString().Should().Be("source_not_granted");
        (await Work()).Should().Be(0);
    }

    [Fact]
    public async Task The_draft_text_is_shown_to_its_owners_and_other_members_only_see_that_one_exists()
    {
        var source = new FakeJobSource();
        var (host, id) = await RunSlotAsync(source);
        await using var _h = host;
        await host.AnswerNextAsync("The dentist visit moved to Monday.");
        await host.TickAsync();

        var owner = Only(await host.OccurrencesAsync(Alice, id));
        var other = Only(await host.OccurrencesAsync(AgentApiHost.Brian, id));

        owner.GetProperty("draft").GetString().Should().Be("The dentist visit moved to Monday.");
        other.GetProperty("draft").ValueKind.Should().Be(JsonValueKind.Null);
        other.GetProperty("hasDraft").GetBoolean().Should().BeTrue();
    }
}
