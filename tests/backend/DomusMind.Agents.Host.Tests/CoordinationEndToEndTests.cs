using System.Text.Json;
using DomusMind.Agents.Contracts;
using FluentAssertions;

namespace DomusMind.Agents.Host.Tests;

/// <summary>
/// The first bounded collaboration (FR-AGENT-COLLABORATION): Owl delegates parts to Beaver and gives one attributed answer. Each
/// test runs the real Program.cs of the core and the real agents host in one process, over PostgreSQL (ADR-0022, ADR-0028).
/// </summary>
public sealed class CoordinationEndToEndTests(AgentsDatabase agentsDatabase) : IClassFixture<AgentsDatabase>
{
    private static string[] Contributions(JsonElement request) =>
        [.. request.GetProperty("contributions").EnumerateArray().Select(c => $"{c.GetProperty("agent").GetString()}:{c.GetProperty("part").GetString()}:{c.GetProperty("status").GetString()}")];

    [Fact]
    public async Task Two_parts_come_back_as_one_answer_that_names_who_did_each_part()
    {
        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase);
        var id = await trip.PostAsync("What do we know about the boiler and the washing machine?");
        await trip.StartHostAsync();

        var answer = await trip.WaitForAsync(id, r => r.GetProperty("status").GetString() is "completed" or "failed");

        answer.GetProperty("status").GetString().Should().Be("completed", answer.ToString());
        answer.GetProperty("answer").GetString().Should().StartWith("Beaver found: ").And.Contain("STUB: ");
        Contributions(answer).Should().BeEquivalentTo(["beaver:part-1:completed", "beaver:part-2:completed"]);
        trip.Model.SpecialistQuestions.Should().HaveCount(2);
        (await trip.CountAsync($"SELECT count(*) FROM platform.work_items WHERE parent_id = '{id}'")).Should().Be(2);
    }

    [Fact]
    public async Task One_part_failing_leaves_a_visible_gap_and_the_answer_does_not_claim_to_be_complete()
    {
        var model = new ScriptedModel { Questions = ["Which month does the boiler service contract renew?", $"{ScriptedModel.FailureMarker} Where is the washing machine guarantee?"] };
        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase, model);
        var id = await trip.PostAsync("What do we know about the boiler and the washing machine?");
        await trip.StartHostAsync();

        var answer = await trip.WaitForAsync(id, r => r.GetProperty("status").GetString() is "completed" or "failed");

        answer.GetProperty("status").GetString().Should().Be("completed", answer.ToString());
        answer.GetProperty("answer").GetString().Should().Contain("not complete").And.Contain("STUB: ");
        Contributions(answer).Should().BeEquivalentTo(["beaver:part-1:completed", "beaver:part-2:failed"]);
    }

    [Fact]
    public async Task Cancelling_while_a_part_runs_shows_no_answer_and_starts_nothing_new()
    {
        var model = new ScriptedModel { HoldSpecialists = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase, model);
        var id = await trip.PostAsync("What do we know about the boiler and the washing machine?");
        await trip.StartHostAsync();
        await model.SpecialistEntered.Task.WaitAsync(TimeSpan.FromSeconds(30));

        (await trip.Member.PostAsync($"/api/agent-requests/{id}/cancel", null)).StatusCode.Should().Be(System.Net.HttpStatusCode.NoContent);
        model.HoldSpecialists!.TrySetResult();
        await Task.Delay(TimeSpan.FromSeconds(3));

        var answer = await trip.GetAsync(id);
        answer.GetProperty("status").GetString().Should().Be("cancelled");
        answer.GetProperty("answer").ValueKind.Should().Be(JsonValueKind.Null);
        (await trip.CountAsync($"SELECT count(*) FROM platform.work_items WHERE root_id = '{id}' AND status = 'completed'"))
            .Should().Be(0, "no part and no root completes after the cancel");
        (await trip.CountAsync($"SELECT count(*) FROM platform.work_items c JOIN platform.work_items r ON r.id = c.parent_id WHERE r.id = '{id}' AND c.created_at > r.cancelled_at"))
            .Should().Be(0, "no child is created after the request was cancelled");
    }

    [Fact]
    public async Task The_same_request_twice_creates_one_request_and_one_child_per_part()
    {
        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase);
        var first = await trip.PostAsync("What do we know about the boiler and the washing machine?", "same-request");
        var second = await trip.PostAsync("What do we know about the boiler and the washing machine?", "same-request");
        await trip.StartHostAsync();

        second.Should().Be(first);
        var answer = await trip.WaitForAsync(first, r => r.GetProperty("status").GetString() is "completed" or "failed");

        answer.GetProperty("status").GetString().Should().Be("completed", answer.ToString());
        (await trip.CountAsync("SELECT count(*) FROM platform.work_items WHERE depth = 0")).Should().Be(1);
        (await trip.CountAsync($"SELECT count(*) FROM platform.work_items WHERE parent_id = '{first}'")).Should().Be(2);
    }

    [Fact]
    public async Task A_grant_revoked_on_the_seam_before_the_answer_means_no_answer_is_shown()
    {
        var model = new ScriptedModel { HoldOwlAfterDelegation = new(TaskCreationOptions.RunContinuationsAsynchronously), OwlAfterDelegation = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase, model, new() { ["Platform:Queue:RequestDeadline"] = "00:00:12" });
        var id = await trip.PostAsync("What do we know about the boiler and the washing machine?");
        await trip.StartHostAsync();
        await model.OwlAfterDelegation!.Task.WaitAsync(TimeSpan.FromSeconds(30));

        trip.Grants.Revoked = true;
        model.HoldOwlAfterDelegation!.TrySetResult();

        var end = await trip.WaitForAsync(id, r => r.GetProperty("status").GetString() is not ("queued" or "claimed"), TimeSpan.FromSeconds(60));
        end.GetProperty("status").GetString().Should().Be("expired", "the core refuses the completion and the item ends by its deadline");
        end.GetProperty("answer").ValueKind.Should().Be(JsonValueKind.Null);
    }
}
