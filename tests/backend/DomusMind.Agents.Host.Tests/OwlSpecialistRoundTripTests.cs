using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using DomusMind.Agents.Contracts;
using FluentAssertions;
using Npgsql;

namespace DomusMind.Agents.Host.Tests;

public sealed class OwlSpecialistRoundTripTests(AgentsDatabase database) : IClassFixture<AgentsDatabase>
{
    private const string Day = "2027-01-18";
    private const string Appointment = "Synthetic household appointment";
    private const string Product = "Synthetic oat milk";
    private const string PrivateNote = "Synthetic private detail";
    private const string NoAccess = "I cannot check those parts from this chat.";

    [Fact]
    public async Task Owl_shows_a_plan_before_one_confirmation_even_with_concurrent_presses()
    {
        var scripted = new ScriptedModel
        {
            ChatScript = (request, _) =>
            {
                var model = request.GetProperty("model").GetString()!;
                var proposed = request.GetProperty("messages").EnumerateArray()
                    .Any(message => message.GetProperty("role").GetString() == "tool");
                return Task.FromResult(proposed ? ScriptedModel.Text(model, "Proposal sent.")
                    : ScriptedModel.ToolCalls(model, [(TelegramToolNames.OfferPlan,
                        """{"title":"Rehearsal","date":"2030-05-04","time":"20:00"}""")]));
            }
        };
        await using var trip = await CoordinationTrip.StartAsync(database, scripted, new(), useRealGrants: true);
        await using var connection = new NpgsqlConnection(trip.CoreConnection);
        await connection.OpenAsync();
        await using var count = new NpgsqlCommand("SELECT count(*) FROM calendar.calendar_events WHERE title = 'Rehearsal'", connection);
        var id = await trip.PostAsync("Schedule Rehearsal for me on 2030-05-04 at 20:00");
        await trip.StartHostAsync();
        var answer = await trip.WaitForAsync(id, Terminal);
        answer.GetProperty("answer").GetString().Should().Contain("Rehearsal").And.Contain("20:00");
        answer.GetProperty("plan").GetProperty("canConfirm").GetBoolean().Should().BeTrue();
        (await count.ExecuteScalarAsync()).Should().Be(0L);

        async Task Confirm()
        {
            using var response = await trip.Member.PostAsync($"/api/agent-requests/{id}/plan/confirm", null);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<JsonElement>();
            result.GetProperty("plan").GetProperty("canConfirm").GetBoolean().Should().BeFalse();
            result.GetProperty("plan").GetProperty("status").GetString().Should().Be("created");
        }

        await Task.WhenAll(Confirm(), Confirm());
        (await count.ExecuteScalarAsync()).Should().Be(1L);
    }

    [Fact]
    public async Task Owl_submits_one_shopping_proposal_and_the_core_reports_the_saved_products()
    {
        var scripted = new ScriptedModel
        {
            ChatScript = (request, _) =>
            {
                var model = request.GetProperty("model").GetString()!;
                var proposed = request.GetProperty("messages").EnumerateArray()
                    .Any(message => message.GetProperty("role").GetString() == "tool");
                return Task.FromResult(proposed ? ScriptedModel.Text(model, "Proposal sent.")
                    : ScriptedModel.ToolCalls(model, [(ToolNames.AddShopping,
                        """{"list":null,"items":[{"name":"bread","quantity":"2 loaves","note":null}],"fromEarlierQuestions":false}""")]));
            }
        };
        await using var trip = await CoordinationTrip.StartAsync(database, scripted, new(), useRealGrants: true);
        await SeedSharedSourcesAsync(trip);
        var id = await trip.PostAsync("Add 2 loaves of bread to the shopping list");
        await trip.StartHostAsync();

        var answer = await trip.WaitForAsync(id, Terminal);
        answer.GetProperty("answer").GetString().Should().Contain("bread").And.Contain("2 loaves");
        answer.GetProperty("shopping").GetProperty("canUndo").GetBoolean().Should().BeTrue();
        using var undo = await trip.Member.PostAsync($"/api/agent-requests/{id}/shopping/undo", null);
        undo.EnsureSuccessStatusCode();
        var result = await undo.Content.ReadFromJsonAsync<JsonElement>();
        result.GetProperty("shopping").GetProperty("status").GetString().Should().Be("undone");
    }

    [Fact]
    public async Task Owl_combines_actual_agenda_and_shopping_reads_with_two_visible_contributions()
    {
        var script = new ModelScript();
        await using var trip = await OpenAsync(script);
        await SeedSharedSourcesAsync(trip);
        var id = await trip.PostAsync("What is on the agenda on January 18, 2027, and what is missing from shopping?");
        await trip.StartHostAsync();

        var answer = await trip.WaitForAsync(id, Terminal);
        answer.GetProperty("status").GetString().Should().Be("completed", answer.ToString());
        answer.GetProperty("agent").GetString().Should().Be("owl");
        answer.GetProperty("answer").GetString().Should().Be($"{Appointment}. Also buy {Product}.");
        answer.GetProperty("contributions").EnumerateArray().Select(part =>
            $"{part.GetProperty("agent").GetString()}:{part.GetProperty("part").GetString()}:{part.GetProperty("status").GetString()}")
            .Should().BeEquivalentTo(["elephant:agenda:completed", "squirrel:shopping:completed"]);
        script.Catalogue.Should().Contain("beaver").And.Contain("elephant").And.Contain("squirrel");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_child_chat_cannot_create_an_adult_specialist_part_through_owl(bool promoteAfterAdmission)
    {
        var script = new ModelScript();
        await using var trip = await OpenAsync(script);
        await ChangeMemberRoleAsync(trip, "Child");
        using var disclosure = await trip.Member.GetAsync("/api/agent-conversations/disclosure");
        disclosure.EnsureSuccessStatusCode();
        var revision = (await disclosure.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("revision").GetString();
        using var receipt = await trip.Member.PostAsJsonAsync("/api/agent-requests",
            new { text = "What is on the agenda and shopping list?", childDisclosureRevision = revision });
        receipt.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var id = (await receipt.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        if (promoteAfterAdmission) await ChangeMemberRoleAsync(trip, "Adult");
        await trip.StartHostAsync();

        var answer = await trip.WaitForAsync(id, Terminal);
        answer.GetProperty("status").GetString().Should().Be("completed", answer.ToString());
        answer.GetProperty("answer").GetString().Should().Be(NoAccess);
        answer.GetProperty("contributions").GetArrayLength().Should().Be(0);
        script.Catalogue.Should().Contain("beaver").And.NotContain("elephant").And.NotContain("squirrel");
    }

    [Fact]
    public async Task Revoking_the_adult_role_after_owl_reads_both_parts_blocks_the_unfinished_answer()
    {
        var script = new ModelScript { HoldAnswer = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        await using var trip = await OpenAsync(script, "00:00:20");
        await SeedSharedSourcesAsync(trip);
        var id = await trip.PostAsync("What is on the agenda and shopping list?");
        await trip.StartHostAsync();
        await script.PartsRead.Task.WaitAsync(TimeSpan.FromSeconds(15));

        await ChangeMemberRoleAsync(trip, "Child");
        script.HoldAnswer.TrySetResult();

        var answer = await trip.WaitForAsync(id, Terminal, TimeSpan.FromSeconds(30));
        answer.GetProperty("status").GetString().Should().Be("expired");
        answer.GetProperty("answer").ValueKind.Should().Be(JsonValueKind.Null);
    }

    private Task<CoordinationTrip> OpenAsync(ModelScript script, string deadline = "00:01:00") =>
        CoordinationTrip.StartAsync(database, new ScriptedModel { ChatScript = script.AnswerAsync },
            new() { ["Platform:Queue:RequestDeadline"] = deadline }, useRealGrants: true);

    private static bool Terminal(JsonElement answer) =>
        answer.GetProperty("status").GetString() is "completed" or "failed" or "expired";

    private static async Task SeedSharedSourcesAsync(CoordinationTrip trip)
    {
        await using var connection = new NpgsqlConnection(trip.CoreConnection);
        await connection.OpenAsync();
        await using var owner = new NpgsqlCommand("SELECT family_id FROM family.family_members WHERE auth_user_id IS NOT NULL", connection);
        var family = (Guid)(await owner.ExecuteScalarAsync())!;
        using var calendar = await trip.Member.PostAsJsonAsync("/api/events",
            new { familyId = family, title = Appointment, date = Day, endDate = Day, description = PrivateNote });
        calendar.IsSuccessStatusCode.Should().BeTrue(await calendar.Content.ReadAsStringAsync());
        using var shopping = await trip.Member.PostAsJsonAsync("/api/shared-lists",
            new { familyId = family, name = "Synthetic weekly shopping", kind = "shopping" });
        shopping.IsSuccessStatusCode.Should().BeTrue(await shopping.Content.ReadAsStringAsync());
        var id = (await shopping.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("listId").GetGuid();
        using var item = await trip.Member.PostAsJsonAsync($"/api/shared-lists/{id}/items", new { name = Product, note = PrivateNote });
        item.IsSuccessStatusCode.Should().BeTrue(await item.Content.ReadAsStringAsync());
    }

    private static async Task ChangeMemberRoleAsync(CoordinationTrip trip, string role)
    {
        await using var connection = new NpgsqlConnection(trip.CoreConnection);
        await connection.OpenAsync();
        await using var update = new NpgsqlCommand(
            "UPDATE family.family_members SET role = @role, is_manager = false WHERE auth_user_id IS NOT NULL", connection);
        update.Parameters.AddWithValue("role", role);
        (await update.ExecuteNonQueryAsync()).Should().Be(1);
    }

    private sealed class ModelScript
    {
        private static readonly JsonSerializerOptions ToolJson = new() { PropertyNameCaseInsensitive = true };
        public TaskCompletionSource PartsRead { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource? HoldAnswer { get; init; }
        public string? Catalogue { get; private set; }

        public async Task<HttpResponseMessage> AnswerAsync(JsonElement request, CancellationToken ct)
        {
            var model = request.GetProperty("model").GetString()!;
            var functions = request.GetProperty("tools").EnumerateArray()
                .Select(tool => tool.GetProperty("function")).ToArray();
            var results = request.GetProperty("messages").EnumerateArray()
                .Where(message => message.GetProperty("role").GetString() == "tool")
                .Select(message => message.GetProperty("content").GetString()!).ToArray();
            var specialist = functions.Select(tool => tool.GetProperty("name").GetString()).SingleOrDefault(
                name => name is ToolNames.ReadAgenda or ToolNames.ReadShopping);
            if (specialist is not null && !functions.Any(tool => tool.GetProperty("name").GetString() == ToolNames.AskSpecialist))
                return Specialist(model, specialist, results);

            Catalogue = functions.Single(tool => tool.GetProperty("name").GetString() == ToolNames.AskSpecialist)
                .GetProperty("description").GetString();
            if (results.Length == 0)
                return ScriptedModel.ToolCalls(model, [
                    (ToolNames.AskSpecialist, """{"agent":"elephant","question":"Shared plans on 2027-01-18?","part":"private thoughts"}"""),
                    (ToolNames.AskSpecialist, """{"agent":"squirrel","question":"What remains on shared shopping lists?","part":"private thoughts"}"""),
                ]);

            if (results.All(result => result.Contains("That tool is not available", StringComparison.Ordinal)))
                return ScriptedModel.Text(model, NoAccess);

            var keys = results.SelectMany(result => Regex.Matches(result, @"Key: (d[0-9a-f]{32})"))
                .Select(match => match.Groups[1].Value).ToArray();
            if (!results.Any(result => result.Contains("Result from ", StringComparison.Ordinal)))
                return ScriptedModel.ToolCalls(model, keys.Select(key =>
                    (ToolNames.ReadSpecialistResult, JsonSerializer.Serialize(new { key }))));

            results.Should().Contain(result => result.Contains("Result from elephant (agenda): " + Appointment))
                .And.Contain(result => result.Contains("Result from squirrel (shopping): " + Product))
                .And.NotContain(result => result.Contains(PrivateNote) || result.Contains("private thoughts"));
            PartsRead.TrySetResult();
            if (HoldAnswer is { } hold)
                await hold.Task.WaitAsync(ct);
            return ScriptedModel.Text(model, $"{Appointment}. Also buy {Product}.");
        }

        private static HttpResponseMessage Specialist(string model, string name, string[] results)
        {
            if (results.Length == 0)
                return ScriptedModel.ToolCalls(model, [(name, name == ToolNames.ReadAgenda ? """{"day":"2027-01-18"}""" : "{}")]);

            var payload = JsonSerializer.Deserialize<string>(results.Single())!;
            payload.Should().NotContain(PrivateNote);
            return name == ToolNames.ReadAgenda
                ? ScriptedModel.Text(model, JsonSerializer.Deserialize<AgendaReadToolResponse>(payload, ToolJson)!.Plans.Single().Title)
                : ScriptedModel.Text(model, JsonSerializer.Deserialize<ShoppingReadToolResponse>(payload, ToolJson)!.Pending.Single().Name);
        }
    }
}
