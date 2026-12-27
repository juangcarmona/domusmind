using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using FluentAssertions;
using Npgsql;
using System.Net;
using System.Net.Http.Json;

namespace DomusMind.Agents.Host.Tests;

public sealed class PersonalAgentExecutionTests(AgentsDatabase agentsDatabase) : IClassFixture<AgentsDatabase>
{
    [Fact]
    public async Task A_bound_personal_revision_uses_the_real_host_and_local_gateway_without_a_catalogue_alias()
    {
        const string question = "Give me one practice idea for drawing leaves.";
        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase);
        using var created = await trip.Member.PostAsJsonAsync("/api/agents/personal-drafts",
            new SavePersonalAgentDraft("Sketchbook", "Help with drawing practice.", null));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var definition = (await created.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;

        // Test the Core and Agents Host against a pre-admitted revision. Public activation and enrolment are separate.
        var id = Guid.NewGuid();
        await using var connection = new NpgsqlConnection(trip.CoreConnection);
        await connection.OpenAsync();
        await using (var seed = new NpgsqlCommand("""
            WITH approved AS (
                UPDATE platform.personal_agent_drafts SET "ActiveRevision" = "Revision"
                WHERE "Id" = @definition RETURNING *
            ), queued AS (
                INSERT INTO platform.work_items
                    (id, kind, agent, payload, status, attempts, max_attempts, deadline_at,
                     lease_generation, idempotency_key, created_at, updated_at, root_id, requester, routing)
                SELECT @id, @kind, "Id"::text, jsonb_build_object(
                    'agentId', "Id", 'revision', "Revision", 'householdId', "HouseholdId",
                    'memberId', "MemberId", 'ownerAccountId', "OwnerAccountId",
                    'conversationId', @conversation, 'text', @question
                ), 'queued', 0, 1, now() + interval '1 minute', 0, @id::text, now(), now(), @id,
                    "OwnerAccountId", @routing FROM approved RETURNING id
            )
            INSERT INTO platform.work_budgets
                (root_id, model_calls_limit, model_calls_used, tokens_limit, tokens_used, children_limit, children_used)
            SELECT id, 2, 0, 5000, 0, 0, 0 FROM queued
            """, connection))
        {
            seed.Parameters.AddWithValue("id", id);
            seed.Parameters.AddWithValue("definition", definition.Id);
            seed.Parameters.AddWithValue("kind", PersonalAgentWork.Kind);
            seed.Parameters.AddWithValue("conversation", Guid.NewGuid());
            seed.Parameters.AddWithValue("question", question);
            seed.Parameters.AddWithValue("routing", WorkRoutings.LocalOnly);
            (await seed.ExecuteNonQueryAsync()).Should().Be(1);
        }

        await trip.StartHostAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var result = new NpgsqlCommand("""
            SELECT w.status, coalesce(w.outcome->>'answer',''), w.outcome_code,
                b.model_calls_used, b.children_used, w.agent
            FROM platform.work_items w JOIN platform.work_budgets b ON w.id = b.root_id WHERE w.id = @id
            """, connection);
        result.Parameters.AddWithValue("id", id);
        while (true)
        {
            await using (var row = await result.ExecuteReaderAsync(timeout.Token))
            {
                (await row.ReadAsync(timeout.Token)).Should().BeTrue();
                var status = row.GetString(0);
                if (status is "completed" or "failed")
                {
                    status.Should().Be("completed", row.IsDBNull(2) ? "the local model returned an answer" : row.GetString(2));
                    row.GetString(1).Should().NotBeNullOrWhiteSpace();
                    row.GetInt32(3).Should().Be(1);
                    row.GetInt32(4).Should().Be(0);
                    row.GetString(5).Should().Be(definition.Id.ToString("D"));
                    break;
                }
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100), timeout.Token);
        }

        trip.Model.OwlCalls.Should().Be(0);
        trip.Model.SpecialistQuestions.Should().ContainSingle().Which.Should().Be(question);
    }
}
