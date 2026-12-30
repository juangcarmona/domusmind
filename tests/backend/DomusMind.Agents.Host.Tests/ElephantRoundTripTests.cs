using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;
using FluentAssertions;
using Npgsql;

namespace DomusMind.Agents.Host.Tests;

/// <summary>Exercises the real queue, host skill, model gateway and Calendar tool around a scripted local model.</summary>
public sealed class ElephantRoundTripTests(AgentApiDatabase coreDatabase, AgentsDatabase agentsDatabase)
    : IClassFixture<AgentApiDatabase>, IClassFixture<AgentsDatabase>
{
    private const string Day = "2027-01-18";
    private const string DayQuery = "/api/agent/agenda/read?day=" + Day;
    private const string SharedTitle = "Synthetic household appointment";
    private const string OtherTitle = "Synthetic other household appointment";
    private const string Model = "dev-stub-1";

    [Fact]
    public async Task Elephant_answers_from_a_typed_shared_plan_through_the_real_agents_host()
    {
        var toolCalls = new ConcurrentQueue<(HttpMethod Method, string Target, string? Scheme)>();
        var upstream = new FakeUpstream(ScriptedAgendaModelAsync);
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase, new RoundTripOptions(
            Upstream: upstream,
            CoreFilter: request =>
            {
                if (request.RequestUri!.AbsolutePath == "/api/agent/agenda/read")
                    toolCalls.Enqueue((request.Method, request.RequestUri.PathAndQuery, request.Headers.Authorization?.Scheme));
                return null;
            },
            IncludeCalendar: true));
        var planId = await SeedAppointmentsAsync();
        using var request = trip.Core.AsMember(HttpMethod.Post, "/api/agent-requests", trip.Member,
            new { text = "What shared appointments do we have on January 18, 2027?", agent = "elephant" });
        using var receipt = await trip.Core.Client.SendAsync(request);
        receipt.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var item = (await receipt.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await trip.StartHostAsync();
        var answer = await trip.WaitForAsync(item, response =>
            response.GetProperty("status").GetString() is "completed" or "failed" or "expired");

        Assert.True(answer.GetProperty("status").GetString() == AgentRequestStatuses.Completed,
            $"Receipt {answer}. Model calls {upstream.Calls.Count}. Tool calls {toolCalls.Count}.");

        answer.GetProperty("agent").GetString().Should().Be("elephant");
        answer.GetProperty("answeredBy").GetProperty("kind").GetString().Should().Be(AnsweredByKinds.Stub);
        answer.GetProperty("answer").GetString().Should().Be($"{SharedTitle} on {Day} [{planId}].");
        toolCalls.Should().ContainSingle().Which.Should().Be((HttpMethod.Get, DayQuery, "Bearer"));
        upstream.Calls.Should().HaveCount(2);
        upstream.Calls.Last().Body.Should().Contain(planId.ToString()).And.NotContain(OtherTitle)
            .And.NotContain("Synthetic private description");
    }

    [Theory]
    [InlineData("owl")]
    [InlineData("elephant")]
    public async Task Que_toca_hoy_includes_tasks_and_routines_with_no_model_call(string agent)
    {
        var upstream = new FakeUpstream((_, _) => Task.FromResult(FakeUpstream.Json(HttpStatusCode.ServiceUnavailable, "{}")));
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase,
            new RoundTripOptions(Upstream: upstream, IncludeCalendar: true, SeedAgenda: true));
        using var request = trip.Core.AsMember(HttpMethod.Post, "/api/agent-requests", trip.Member,
            new { text = "Que toca hoy?", agent });
        using var receipt = await trip.Core.Client.SendAsync(request);
        receipt.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var item = (await receipt.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await trip.StartHostAsync();
        var answer = await trip.WaitForAsync(item, response =>
            response.GetProperty("status").GetString() is "completed" or "failed" or "expired");

        answer.GetProperty("status").GetString().Should().Be(AgentRequestStatuses.Completed, answer.ToString());
        answer.GetProperty("answer").GetString().Should().Contain("Pack fruit").And.Contain("Daily routine").And.Contain("Brian");
        upstream.Calls.Should().BeEmpty();
    }

    private async Task<Guid> SeedAppointmentsAsync()
    {
        var id = Guid.NewGuid();
        await using var connection = new NpgsqlConnection(coreDatabase.ConnectionString);
        await connection.OpenAsync();
        await using var insert = new NpgsqlCommand("""
            INSERT INTO calendar.calendar_events
                (id, family_id, title, description, status, event_time_kind, event_date, color, created_at_utc, participant_ids, reminder_offsets)
            VALUES
                (@id, @family, @title, 'Synthetic private description', 'Scheduled', 'Day', @day, '#3B82F6', now(), '[]', '[]'),
                (@other_id, @other_family, @other_title, NULL, 'Scheduled', 'Day', @day, '#3B82F6', now(), '[]', '[]')
            """, connection);
        insert.Parameters.AddWithValue("id", id);
        insert.Parameters.AddWithValue("family", AgentApiHost.Household);
        insert.Parameters.AddWithValue("title", SharedTitle);
        insert.Parameters.AddWithValue("day", DateOnly.ParseExact(Day, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        insert.Parameters.AddWithValue("other_id", Guid.NewGuid());
        insert.Parameters.AddWithValue("other_family", AgentApiHost.OtherHousehold);
        insert.Parameters.AddWithValue("other_title", OtherTitle);
        await insert.ExecuteNonQueryAsync();
        return id;
    }

    private static async Task<HttpResponseMessage> ScriptedAgendaModelAsync(HttpRequestMessage request, CancellationToken ct)
    {
        using var turn = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
        var messages = turn.RootElement.GetProperty("messages").EnumerateArray().ToArray();
        var result = messages.SingleOrDefault(message => message.GetProperty("role").GetString() == "tool");
        if (result.ValueKind == JsonValueKind.Undefined)
        {
            turn.RootElement.GetProperty("tools").EnumerateArray().Select(tool =>
                tool.GetProperty("function").GetProperty("name").GetString()).Should().BeEquivalentTo(ToolNames.ReadAgenda, ToolNames.RecallRememberedFacts);
            return FakeUpstream.Json(HttpStatusCode.OK, """
                {"id":"chatcmpl-agenda","object":"chat.completion","created":1,"model":"dev-stub-1",
                 "choices":[{"index":0,"message":{"role":"assistant","content":null,"tool_calls":[
                   {"id":"call_agenda","type":"function","function":{"name":"read_agenda","arguments":"{\"day\":\"2027-01-18\"}"}}
                 ]},"finish_reason":"tool_calls"}],"usage":{"prompt_tokens":7,"completion_tokens":3,"total_tokens":10}}
                """);
        }

        // The chat adapter represents the tool's serialized JSON output as a JSON string.
        var serializedResult = JsonSerializer.Deserialize<string>(result.GetProperty("content").GetString()!)!;
        var evidence = JsonSerializer.Deserialize<AgendaReadToolResponse>(serializedResult,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        var plan = evidence.Plans.Should().ContainSingle().Subject;
        return FakeUpstream.Json(HttpStatusCode.OK,
            FakeUpstream.ChatAnswer($"{plan.Title} on {evidence.Day:yyyy-MM-dd} [{plan.PlanId}].", Model));
    }
}
