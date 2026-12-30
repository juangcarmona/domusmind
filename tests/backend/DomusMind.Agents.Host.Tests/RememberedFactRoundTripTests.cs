using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using FluentAssertions;
using Npgsql;

namespace DomusMind.Agents.Host.Tests;

public sealed class RememberedFactRoundTripTests(AgentsDatabase database) : IClassFixture<AgentsDatabase>
{
    private const string Tool = "recall_remembered_facts";

    [Fact]
    public async Task A_new_chat_consults_only_relevant_authorized_facts_before_suggesting_a_plan()
    {
        var scripted = new ScriptedModel { ChatScript = (body, _) => Task.FromResult(Plan(body)) };
        await using var trip = await CoordinationTrip.StartAsync(database, scripted, useRealGrants: true);
        var family = (await trip.Member.GetFromJsonAsync<JsonElement>("/api/families/mine")).GetProperty("familyId").GetGuid();
        var account = (await trip.Member.GetFromJsonAsync<JsonElement>("/api/auth/me")).GetProperty("userId").GetGuid();
        await using (var sql = new NpgsqlConnection(trip.CoreConnection))
        {
            await sql.OpenAsync();
            await using var insert = new NpgsqlCommand("""
                INSERT INTO knowledge.remembered_facts
                    (id, family_id, speaker_account_id, subject_member_id, audience, topic, statement, confirmed_at, requires_consent, approved_by_account_id)
                VALUES
                    (gen_random_uuid(), @family, @account, gen_random_uuid(), 'family', 'comida', @allergy, now(), true, @account),
                    (gen_random_uuid(), @family, @account, gen_random_uuid(), 'family', 'deportes', @preference, now(), false, null),
                    (gen_random_uuid(), @family, gen_random_uuid(), gen_random_uuid(), 'personal', 'deportes', 'Hidden preference', now(), false, null),
                    (gen_random_uuid(), gen_random_uuid(), @account, gen_random_uuid(), 'family', 'deportes', 'Other family', now(), false, null),
                    (gen_random_uuid(), @family, @account, gen_random_uuid(), 'family', 'deportes', 'Old preference', now() - interval '13 months', false, null)
                """, sql);
            insert.Parameters.AddWithValue("family", family);
            insert.Parameters.AddWithValue("account", account);
            insert.Parameters.AddWithValue("allergy", "Juanito tiene alergia al anacardo, pistacho, avellana y nuez. Llevar su adrenalina según el plan familiar.");
            insert.Parameters.AddWithValue("preference", "A Julia no le gustan los deportes de riesgo. Consulta con Julia antes de proponerlos.");
            await insert.ExecuteNonQueryAsync();
        }

        var lunch = await trip.PostAsync("Propón un plan de comida para el sábado.");
        var sports = await trip.PostAsync("Propón un plan de deportes para el sábado.");
        await trip.StartHostAsync();
        var lunchResult = await trip.WaitForAsync(lunch, result => result.GetProperty("status").GetString() is "completed" or "failed" or "expired");
        var sportsResult = await trip.WaitForAsync(sports, result => result.GetProperty("status").GetString() is "completed" or "failed" or "expired");
        lunchResult.GetProperty("status").GetString().Should().Be("completed", lunchResult.ToString());
        sportsResult.GetProperty("status").GetString().Should().Be("completed", sportsResult.ToString());
        lunchResult.GetProperty("answer").GetString().Should().Contain("anacardo, pistacho, avellana y nuez").And.Contain("adrenalina").And.NotContain("Julia");
        sportsResult.GetProperty("answer").GetString().Should().Contain("Julia").And.NotContain("Juanito");
    }

    private static HttpResponseMessage Plan(JsonElement request)
    {
        var model = request.GetProperty("model").GetString()!;
        var messages = request.GetProperty("messages").EnumerateArray().ToArray();
        var result = messages.LastOrDefault(message => message.GetProperty("role").GetString() == "tool");
        if (result.ValueKind != JsonValueKind.Undefined)
        {
            var json = JsonSerializer.Deserialize<string>(result.GetProperty("content").GetString()!)!;
            json.Should().NotContain("Hidden preference").And.NotContain("Other family").And.NotContain("Old preference");
            var found = JsonSerializer.Deserialize<JsonElement>(json);
            if (json.Contains("Julia", StringComparison.Ordinal))
                found.GetProperty("confirmationRequired").GetBoolean().Should().BeTrue();
            var facts = found.GetProperty("facts").EnumerateArray();
            return ScriptedModel.Text(model, string.Join("\n", facts.Select(fact => fact.GetProperty("statement").GetString())));
        }

        request.GetProperty("tools").EnumerateArray().Should().Contain(tool => tool.GetProperty("function").GetProperty("name").GetString() == Tool);
        var question = messages.Last(message => message.GetProperty("role").GetString() == "user").GetProperty("content").GetString()!;
        var query = question.Contains("comida", StringComparison.Ordinal) ? "comida" : "deportes";
        return ScriptedModel.ToolCalls(model, [(Tool, JsonSerializer.Serialize(new { query }))]);
    }
}
