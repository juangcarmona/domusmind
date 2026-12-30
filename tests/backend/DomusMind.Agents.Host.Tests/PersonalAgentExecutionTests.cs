using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Removals.Contracts;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace DomusMind.Agents.Host.Tests;

public sealed class PersonalAgentExecutionTests(AgentsDatabase agentsDatabase) : IClassFixture<AgentsDatabase>
{
    [Fact]
    public async Task A_bound_personal_revision_uses_the_real_host_and_local_gateway_without_a_catalogue_alias()
    {
        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase);
        await AssertPersonalReplyAsync(trip, "dev-stub-1", AnsweredByKinds.Stub, TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task A_typed_private_agent_reads_the_agenda_through_the_core_with_a_scripted_model()
    {
        const string day = "2030-01-15";
        const string completion = "I read the Agenda for that day.";
        var modelRequests = new System.Collections.Concurrent.ConcurrentQueue<JsonElement>();
        var model = new ScriptedModel
        {
            ChatScript = (request, _) =>
            {
                modelRequests.Enqueue(request.Clone());
                var modelId = request.GetProperty("model").GetString()!;
                var hasToolResult = request.GetProperty("messages").EnumerateArray()
                    .Any(message => message.GetProperty("role").GetString() == "tool");
                return Task.FromResult(hasToolResult ? ScriptedModel.Text(modelId, completion) :
                    ScriptedModel.ToolCalls(modelId, [(ToolNames.ReadAgenda, JsonSerializer.Serialize(new { day }))]));
            },
        };

        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase, model);
        using var created = await trip.Member.PostAsJsonAsync("/api/agents/personal-drafts",
            new SavePersonalAgentDraft("Briefing", "Explain the authorized Agenda.", null, AgentType: "elephant"));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var definition = (await created.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;
        var route = $"/api/agents/personal/{definition.Id}";
        using var confirmed = await trip.Member.PostAsJsonAsync($"{route}/confirmation", new ConfirmPersonalAgent(definition.Revision, true));
        confirmed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var sent = await trip.Member.PostAsJsonAsync($"{route}/chat",
            new NewPersonalAgentMessage("Read my Agenda for January 15.", Guid.NewGuid(), definition.Revision));
        sent.StatusCode.Should().Be(HttpStatusCode.Accepted);

        await trip.StartHostAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        PersonalAgentTurn turn;
        do
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100), timeout.Token);
            var view = (await trip.Member.GetFromJsonAsync<PersonalAgentChatView>($"{route}/chat", timeout.Token))!;
            turn = view.Turns.Should().ContainSingle().Subject;
        } while (turn.Status is "queued" or "claimed");

        turn.Status.Should().Be("completed");
        turn.Answer.Should().Be(completion);
        var requests = modelRequests.ToArray();
        requests.Should().HaveCount(2);
        requests[0].GetProperty("tools").EnumerateArray()
            .Select(tool => tool.GetProperty("function").GetProperty("name").GetString()).Should().Equal(ToolNames.ReadAgenda);
        var tool = requests[1].GetProperty("messages").EnumerateArray()
            .Single(message => message.GetProperty("role").GetString() == "tool");
        tool.GetProperty("content").ToString().Should().Contain(day);
    }

    [RealModelFact]
    public async Task A_bound_personal_revision_answers_with_the_configured_local_model()
    {
        var model = Environment.GetEnvironmentVariable(RealModelFactAttribute.ModelVariable) ?? "default";
        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase, settings: new()
        {
            ["Models:Endpoints:0:BaseUrl"] = Environment.GetEnvironmentVariable(RealModelFactAttribute.EndpointVariable),
            ["Models:Endpoints:0:ApiKey"] = Environment.GetEnvironmentVariable(RealModelFactAttribute.KeyVariable),
            ["Models:Endpoints:0:IsStub"] = "false",
            ["Models:Endpoints:0:Models:0"] = model,
        }, upstream: new HttpClientHandler());
        await AssertPersonalReplyAsync(trip, model, AnsweredByKinds.Real, TimeSpan.FromSeconds(80));
    }

    private static async Task AssertPersonalReplyAsync(CoordinationTrip trip, string model, string expectedOrigin, TimeSpan timeoutDuration)
    {
        const string question = "Give me one practice idea for drawing leaves.";
        using var created = await trip.Member.PostAsJsonAsync("/api/agents/personal-drafts",
            new SavePersonalAgentDraft("Sketchbook", "Help with drawing practice.", null));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var definition = (await created.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;

        var route = $"/api/agents/personal/{definition.Id}";
        using var confirm = await trip.Member.PostAsJsonAsync($"{route}/confirmation", new ConfirmPersonalAgent(definition.Revision, true));
        confirm.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var sent = await trip.Member.PostAsJsonAsync($"{route}/chat", new NewPersonalAgentMessage(question, Guid.NewGuid(), definition.Revision));
        sent.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var id = (await sent.Content.ReadFromJsonAsync<PersonalAgentMessageAccepted>())!.Id;
        await using var connection = new NpgsqlConnection(trip.CoreConnection);
        await connection.OpenAsync();

        await trip.StartHostAsync(model);
        using var timeout = new CancellationTokenSource(timeoutDuration);
        await using var result = new NpgsqlCommand("""
            SELECT w.status, coalesce(w.outcome->>'answer',''), w.outcome_code,
                b.model_calls_used, b.children_used, w.agent, w.outcome->'answeredBy'->>'kind'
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
                    row.GetString(6).Should().Be(expectedOrigin);
                    break;
                }
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100), timeout.Token);
        }

        var chat = await trip.Member.GetFromJsonAsync<PersonalAgentChatView>($"{route}/chat", timeout.Token);
        chat!.AgentId.Should().Be(definition.Id);
        chat.CanSend.Should().BeTrue();
        var turn = chat.Turns.Should().ContainSingle().Subject;
        turn.Id.Should().Be(id);
        turn.Question.Should().Be(question);
        turn.Status.Should().Be("completed");
        turn.Answer.Should().NotBeNullOrWhiteSpace();

        trip.Model.OwlCalls.Should().Be(0);
        trip.Model.SpecialistQuestions.Should().ContainSingle().Which.Should().Be(question);
    }

    [Fact]
    public async Task Ledger_retirement_blocks_a_personal_definition_and_claim_brought_back_from_an_older_core_copy()
    {
        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase);
        using var created = await trip.Member.PostAsJsonAsync("/api/agents/personal-drafts",
            new SavePersonalAgentDraft("Old sketchbook", "Original instructions.", null));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var definition = (await created.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;

        await using var connection = new NpgsqlConnection(trip.CoreConnection);
        await connection.OpenAsync();
        await using (var snapshot = new NpgsqlCommand("""
            CREATE TEMP TABLE old_personal_definition AS
            SELECT * FROM platform.personal_agent_drafts WHERE "Id" = @definition
            """, connection))
        {
            snapshot.Parameters.AddWithValue("definition", definition.Id);
            await snapshot.ExecuteNonQueryAsync();
        }

        using var removed = await trip.Member.DeleteAsync($"/api/agents/personal-drafts/{definition.Id}?revision={definition.Revision}");
        removed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await using (var restore = new NpgsqlCommand("""
            INSERT INTO platform.personal_agent_drafts SELECT * FROM old_personal_definition
            """, connection))
        {
            (await restore.ExecuteNonQueryAsync()).Should().Be(1);
        }

        var drafts = await trip.Member.GetFromJsonAsync<PersonalAgentDraftList>("/api/agents/personal-drafts");
        drafts!.Drafts.Should().BeEmpty();
        using var edit = await trip.Member.PutAsJsonAsync($"/api/agents/personal-drafts/{definition.Id}",
            new SavePersonalAgentDraft("Retired", "Do not replace", definition.Revision));
        edit.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var hidden = await trip.Member.GetAsync($"/api/agents/personal/{definition.Id}/chat");
        hidden.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var id = Guid.NewGuid();
        await QueuePersonalAsync(connection, definition.Id, id, "This request must never reach the model.");
        await trip.StartHostAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var status = new NpgsqlCommand("SELECT status FROM platform.work_items WHERE id = @id", connection);
        status.Parameters.AddWithValue("id", id);
        while ((string?)await status.ExecuteScalarAsync(timeout.Token) != "failed")
            await Task.Delay(TimeSpan.FromMilliseconds(100), timeout.Token);

        trip.Model.OwlCalls.Should().Be(0);
        trip.Model.SpecialistQuestions.Should().BeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_older_open_Core_snapshot_cannot_run_with_a_retired_execution_authorization(bool household)
    {
        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase);
        using var created = await trip.Member.PostAsJsonAsync("/api/agents/personal-drafts",
            new SavePersonalAgentDraft("Sketchbook", "Original instructions.", null));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var definition = (await created.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;

        await using var connection = new NpgsqlConnection(trip.CoreConnection);
        await connection.OpenAsync();
        var id = Guid.NewGuid();
        await QueuePersonalAsync(connection, definition.Id, id, "The old snapshot must not run this work.");
        await using var authorization = new NpgsqlCommand("""
            SELECT payload ->> @field FROM platform.work_items WHERE id = @id
            """, connection);
        authorization.Parameters.AddWithValue("id", id);
        authorization.Parameters.AddWithValue("field", household ? "householdExecutionId" : "executionAuthorizationId");
        var oldId = (string)(await authorization.ExecuteScalarAsync())!;

        // Core still has its older open state. The independent database retains the newer stop.
        await using (var scope = trip.CoreServices.CreateAsyncScope())
        {
            var ledger = scope.ServiceProvider.GetRequiredService<IRemovalLedger>();
            await ledger.RecordAsync(new NewRemoval(household ? "personal-household-execution" : "personal-agent-execution",
                oldId, RemovalReasons.Revoked, Retired: true), CancellationToken.None);
        }

        var route = $"/api/agents/personal/{definition.Id}/chat";
        var view = (await trip.Member.GetFromJsonAsync<PersonalAgentChatView>(route))!;
        view.State.Should().Be(household ? "household_stopped" : "paused");
        view.CanSend.Should().BeFalse();
        using var refused = await trip.Member.PostAsJsonAsync(route,
            new NewPersonalAgentMessage("Must not start after restore", Guid.NewGuid(), definition.Revision));
        refused.StatusCode.Should().Be(HttpStatusCode.Conflict);

        await trip.StartHostAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var status = new NpgsqlCommand("SELECT status FROM platform.work_items WHERE id = @id", connection);
        status.Parameters.AddWithValue("id", id);
        while ((string?)await status.ExecuteScalarAsync(timeout.Token) != "failed")
            await Task.Delay(TimeSpan.FromMilliseconds(100), timeout.Token);

        trip.Model.OwlCalls.Should().Be(0);
        trip.Model.SpecialistQuestions.Should().BeEmpty();
    }

    [Fact]
    public async Task A_superseded_revision_stays_closed_after_restoring_an_old_definition()
    {
        await using var trip = await CoordinationTrip.StartAsync(agentsDatabase);
        using var created = await trip.Member.PostAsJsonAsync("/api/agents/personal-drafts",
            new SavePersonalAgentDraft("Sketchbook", "Original instructions.", null));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var definition = (await created.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;
        var route = $"/api/agents/personal/{definition.Id}";
        using var approval = await trip.Member.PostAsJsonAsync($"{route}/confirmation", new ConfirmPersonalAgent(definition.Revision, true));
        approval.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await using var connection = new NpgsqlConnection(trip.CoreConnection);
        await connection.OpenAsync();
        await using (var snapshot = new NpgsqlCommand("""
            CREATE TEMP TABLE old_personal_definition AS
            SELECT * FROM platform.personal_agent_drafts WHERE "Id" = @definition
            """, connection))
        {
            snapshot.Parameters.AddWithValue("definition", definition.Id);
            await snapshot.ExecuteNonQueryAsync();
        }

        using var edited = await trip.Member.PutAsJsonAsync($"/api/agents/personal-drafts/{definition.Id}",
            new SavePersonalAgentDraft("Updated sketchbook", "Risk removed from these instructions.", definition.Revision));
        edited.StatusCode.Should().Be(HttpStatusCode.OK);
        await using (var restore = new NpgsqlCommand("""
            UPDATE platform.personal_agent_drafts AS live SET
                "Revision" = old."Revision", "ActiveRevision" = old."ActiveRevision",
                "ExecutionAuthorizationId" = old."ExecutionAuthorizationId"
            FROM old_personal_definition AS old WHERE live."Id" = old."Id"
            """, connection))
            (await restore.ExecuteNonQueryAsync()).Should().Be(1);

        var restored = (await trip.Member.GetFromJsonAsync<PersonalAgentChatView>($"{route}/chat"))!;
        restored.State.Should().Be("superseded");
        restored.CanSend.Should().BeFalse();
        restored.CanSetAvailability.Should().BeFalse();
        using var confirm = await trip.Member.PostAsJsonAsync($"{route}/confirmation", new ConfirmPersonalAgent(definition.Revision, true));
        confirm.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var resume = await trip.Member.PutAsJsonAsync($"{route}/availability", new PersonalAgentAvailability(definition.Revision, true));
        resume.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var send = await trip.Member.PostAsJsonAsync($"{route}/chat",
            new NewPersonalAgentMessage("Instructions that were superseded must never be used", Guid.NewGuid(), definition.Revision));
        send.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private static async Task QueuePersonalAsync(NpgsqlConnection connection, Guid definition, Guid id, string question)
    {
        await using (var seed = new NpgsqlCommand("""
            WITH approved AS (
                UPDATE platform.personal_agent_drafts SET "ActiveRevision" = "Revision",
                    "ExecutionAuthorizationId" = coalesce("ExecutionAuthorizationId", @execution)
                WHERE "Id" = @definition RETURNING *
            ), queued AS (
                INSERT INTO platform.work_items
                    (id, kind, agent, payload, status, attempts, max_attempts, deadline_at,
                     lease_generation, idempotency_key, created_at, updated_at, root_id, requester, routing)
                SELECT @id, @kind, "Id"::text, jsonb_build_object(
                    'agentId', "Id", 'revision', "Revision", 'householdId', "HouseholdId",
                    'memberId', "MemberId", 'ownerAccountId', "OwnerAccountId",
                    'conversationId', @conversation, 'executionAuthorizationId', "ExecutionAuthorizationId",
                    'householdExecutionId', "HouseholdId", 'text', @question
                ), 'queued', 0, 1, now() + interval '1 minute', 0, @id::text, now(), now(), @id,
                    "OwnerAccountId", @routing FROM approved RETURNING id
            )
            INSERT INTO platform.work_budgets
                (root_id, model_calls_limit, model_calls_used, tokens_limit, tokens_used, children_limit, children_used)
            SELECT id, 2, 0, 5000, 0, 0, 0 FROM queued
            """, connection))
        {
            seed.Parameters.AddWithValue("id", id);
            seed.Parameters.AddWithValue("definition", definition);
            seed.Parameters.AddWithValue("kind", PersonalAgentWork.Kind);
            seed.Parameters.AddWithValue("conversation", definition);
            seed.Parameters.AddWithValue("execution", Guid.NewGuid());
            seed.Parameters.AddWithValue("question", question);
            seed.Parameters.AddWithValue("routing", WorkRoutings.LocalOnly);
            (await seed.ExecuteNonQueryAsync()).Should().Be(1);
        }

    }

}
