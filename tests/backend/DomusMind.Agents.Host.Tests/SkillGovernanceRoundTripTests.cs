using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Skills;
using DomusMind.Agents.Host.Tests.Skills;
using DomusMind.Api.Tests.Platform;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Agents.Host.Tests;

/// <summary>Steps both skill round trips share: the core and the real agents host over PostgreSQL, a scripted verifier model, nothing else faked.</summary>
internal static class SkillTrip
{
    public static async Task<RoundTrip> StartAsync(AgentApiDatabase core, AgentsDatabase agents, bool reviewedSkillOptIn = false) =>
        await RoundTrip.StartAsync(core, agents, new RoundTripOptions(ReviewedSkillOptIn: reviewedSkillOptIn, HostServices: services =>
            services.AddSingleton<IVerifierModel>(new ScriptedVerifierModel((_, _) =>
                new VerifierReply("I do not know that.", [ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult])))));

    /// <summary>Owl proposes a small wording change through the core, before the host runs. Returns the proposal item's id.</summary>
    public static async Task<Guid> OwlProposesAsync(RoundTrip trip, string line)
    {
        await trip.Core.PostRequestAsync(trip.Member, "What is for dinner on Friday?");
        var owl = (await trip.Core.ClaimAsync())!;
        var current = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "skills", "owl", "v3.md"));
        var request = trip.Core.WithBearer(HttpMethod.Post, $"/api/agent/work/{owl.Item.Id}/skills/owl/proposals", owl.WorkToken,
            new ProposeSkillVersionRequest("markdown", current.TrimEnd() + "\n" + line + "\n", "Shorter sentences"));
        var response = await trip.Core.Client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        return (await response.Content.ReadFromJsonAsync<ProposedSkillResponse>())!.Id;
    }

    public static async Task<JsonElement[]> NoticesAsync(RoundTrip trip)
    {
        var response = await trip.Core.Client.SendAsync(trip.Core.AsMember(HttpMethod.Get, "/api/platform/operator-notices", AgentApiHost.Operator));
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return [.. json.RootElement.EnumerateArray().Select(e => e.Clone())];
    }

    public static async Task<T> EventuallyAsync<T>(Func<Task<T>> probe, Func<T, bool> done, string what)
    {
        var until = DateTime.UtcNow + RoundTrip.Patience;
        while (DateTime.UtcNow < until)
        {
            var found = await probe();
            if (done(found)) return found;
            await Task.Delay(100);
        }

        throw new TimeoutException($"Timed out waiting for {what}.");
    }

    public static async Task<string?> StateOfAsync(AgentsDatabase agents, int number)
    {
        await using var connection = new NpgsqlConnection(agents.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT state FROM skill_versions WHERE skill = 'owl' AND number = @n", connection);
        command.Parameters.AddWithValue("n", number);
        return (string?)await command.ExecuteScalarAsync();
    }

    public static async Task<string?> ActorOfAsync(AgentsDatabase agents, int number, string toState)
    {
        await using var connection = new NpgsqlConnection(agents.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT e.actor_kind || ':' || e.actor_id FROM skill_events e JOIN skill_versions v ON v.id = e.version_id WHERE v.skill = 'owl' AND v.number = @n AND e.to_state = @t ORDER BY e.at DESC LIMIT 1", connection);
        command.Parameters.AddWithValue("n", number);
        command.Parameters.AddWithValue("t", toState);
        return (string?)await command.ExecuteScalarAsync();
    }
}

/// <summary>
/// With the switch off a small improvement waits; the operator sees the notice, approves the exact digest through the core, and the host
/// applies it (ADR-0022 decision 9, BR-SKILL-ACTIVATION). Core, queue, host and agents database are real.
/// </summary>
public sealed class SkillApprovalRoundTripTests(AgentApiDatabase core, AgentsDatabase agents) : IClassFixture<AgentApiDatabase>, IClassFixture<AgentsDatabase>
{
    [Fact]
    public async Task A_proposal_waits_the_operator_is_told_and_an_approval_reaches_the_store_as_work()
    {
        await using var trip = await SkillTrip.StartAsync(core, agents);
        await SkillTrip.OwlProposesAsync(trip, "- Use short sentences.");
        await trip.StartHostAsync();

        var notice = (await SkillTrip.EventuallyAsync(() => SkillTrip.NoticesAsync(trip), n => n.Length > 0, "the waiting notice"))[0];

        notice.GetProperty("kind").GetString().Should().Be(OperatorNoticeKinds.SkillWaiting);
        notice.GetProperty("skill").GetString().Should().Be("owl");
        notice.GetProperty("reach").GetString().Should().Be("Small");
        (await SkillTrip.StateOfAsync(agents, 2)).Should().Be("WAITING");
        (await SkillTrip.StateOfAsync(agents, 1)).Should().Be("ACTIVE");

        var version = notice.GetProperty("versionId").GetGuid();
        var digest = notice.GetProperty("digest").GetString()!;
        var edited = await trip.Core.Client.SendAsync(SkillApi.Decide(trip.Core, AgentApiHost.Operator, version, new string('0', 64), "approve"));
        var notManager = await trip.Core.Client.SendAsync(SkillApi.Decide(trip.Core, AgentApiHost.Brian, version, digest, "approve"));
        edited.StatusCode.Should().Be(HttpStatusCode.Conflict);
        notManager.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await SkillTrip.StateOfAsync(agents, 2)).Should().Be("WAITING", "a refused decision changes nothing");

        var approved = await trip.Core.Client.SendAsync(SkillApi.Decide(trip.Core, AgentApiHost.Operator, version, digest, "approve"));
        approved.StatusCode.Should().Be(HttpStatusCode.Accepted);

        await SkillTrip.EventuallyAsync(() => SkillTrip.StateOfAsync(agents, 2), state => state == "ACTIVE", "the approved version to become active");
        (await SkillTrip.StateOfAsync(agents, 1)).Should().Be("RETIRED");
        (await SkillTrip.ActorOfAsync(agents, 2, "ACTIVE")).Should().Be($"operator:{AgentApiHost.Operator}");
    }
}

/// <summary>With the switch on, the same small improvement is activated by the check and the operator is told.</summary>
public sealed class SkillAutomaticActivationRoundTripTests(AgentApiDatabase core, AgentsDatabase agents) : IClassFixture<AgentApiDatabase>, IClassFixture<AgentsDatabase>
{
    [Fact]
    public async Task With_the_switch_on_a_small_improvement_is_activated_and_the_operator_is_told()
    {
        await using var trip = await SkillTrip.StartAsync(core, agents, reviewedSkillOptIn: true);
        (await trip.Core.Client.SendAsync(SkillApi.SetSwitch(trip.Core, AgentApiHost.Operator, true))).StatusCode.Should().Be(HttpStatusCode.OK);
        await SkillTrip.OwlProposesAsync(trip, "- Use short sentences.");
        await trip.StartHostAsync();

        var notice = (await SkillTrip.EventuallyAsync(() => SkillTrip.NoticesAsync(trip), n => n.Length > 0, "the automatic activation notice"))[0];

        notice.GetProperty("kind").GetString().Should().Be(OperatorNoticeKinds.SkillAutoActivated);
        (await SkillTrip.StateOfAsync(agents, 2)).Should().Be("ACTIVE");
        (await SkillTrip.StateOfAsync(agents, 1)).Should().Be("RETIRED");
        (await SkillTrip.ActorOfAsync(agents, 2, "ACTIVE")).Should().Be("verifier:skill-verifier");
    }

}

/// <summary>A wide proposal waits for a person even with the switch on. Own class, so it has its own agents database.</summary>
public sealed class SkillWideRoundTripTests(AgentApiDatabase core, AgentsDatabase agents) : IClassFixture<AgentApiDatabase>, IClassFixture<AgentsDatabase>
{
    [Fact]
    public async Task A_wide_proposal_waits_even_with_the_switch_on()
    {
        await using var trip = await SkillTrip.StartAsync(core, agents, reviewedSkillOptIn: true);
        (await trip.Core.Client.SendAsync(SkillApi.SetSwitch(trip.Core, AgentApiHost.Operator, true))).EnsureSuccessStatusCode();
        await SkillTrip.OwlProposesAsync(trip, "- Never read the member's documents aloud.");
        await trip.StartHostAsync();

        var notice = (await SkillTrip.EventuallyAsync(() => SkillTrip.NoticesAsync(trip), n => n.Length > 0, "the waiting notice"))[0];

        notice.GetProperty("kind").GetString().Should().Be(OperatorNoticeKinds.SkillWaiting);
        notice.GetProperty("reach").GetString().Should().Be("Wide");
    }
}
