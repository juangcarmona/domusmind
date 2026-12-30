using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Agents.Host.Tests;

public sealed class RememberedBoilerRoundTripTests(AgentsDatabase database) : IClassFixture<AgentsDatabase>
{
    private const string Remember = "remember_home_reference";
    private const string Recall = "recall_home_reference";
    private const string Teach = "Recuerda que la caldera es la de Paracuellos.";
    private const string Ask = "¿Cómo está la caldera?";
    private const string Entity = "sensor.boiler_paracuellos";
    private const string Facts = "/api/knowledge/home-references";

    [Theory]
    [InlineData("gecko")]
    [InlineData("owl")]
    public async Task A_new_chat_resolves_the_remembered_boiler_and_reads_its_live_state_until_undone(string agent)
    {
        var scripted = new ScriptedModel { ChatScript = (body, _) => Task.FromResult(Answer(body)) };
        var readings = new SimulatedHomeAssistant(TimeProvider.System);
        await using var trip = await OpenAsync(scripted, readings);

        var ambiguous = await AskAsync(trip, Ask, agent: agent);
        ambiguous.Answer.Should().Be("¿De qué vivienda?");
        readings.Reads.Should().Be(0);

        var learned = await AskAsync(trip, Teach, agent: agent);
        learned.Answer.Should().Contain("Paracuellos").And.Contain("solo para ti");
        var fact = (await trip.Member.GetFromJsonAsync<JsonElement[]>(Facts))!.Should().ContainSingle().Subject;
        fact.GetProperty("home").GetString().Should().Be("Paracuellos");

        readings.Set(Entity, "heating", null, DateTimeOffset.UtcNow.AddMinutes(-1));
        var answer = await AskAsync(trip, Ask, agent: agent);
        answer.Conversation.Should().NotBe(learned.Conversation);
        answer.Answer.Should().Contain("heating").And.Contain("Paracuellos").And.Contain("Reported");
        readings.Reads.Should().Be(1);

        using var removed = await trip.Member.DeleteAsync(Facts + "/" + fact.GetProperty("id").GetGuid());
        removed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await trip.Member.GetFromJsonAsync<JsonElement[]>(Facts)).Should().BeEmpty();
        (await AskAsync(trip, Ask, learned.Conversation, agent)).Answer.Should().Be("¿De qué vivienda?");
        readings.Reads.Should().Be(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Revocation_after_recalling_blocks_the_boiler_state_and_future_recall(bool restrictDevice)
    {
        CoordinationTrip trip = null!;
        var scripted = new ScriptedModel
        {
            ChatScript = async (body, _) =>
            {
                if (Results(body) is [var recall] && JsonSerializer.Deserialize<JsonElement>(recall).GetProperty("status").GetString() == "found")
                {
                    if (restrictDevice)
                    {
                        await using var scope = trip.CoreServices.CreateAsyncScope();
                        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
                        var home = await db.HomeAssistantConnections.Include(c => c.Entities).SingleAsync(c => c.Name == "Paracuellos");
                        home.RestrictEntity(Entity, true);
                        await db.SaveChangesAsync();
                    }
                    else
                    {
                        var id = JsonSerializer.Deserialize<JsonElement>(recall).GetProperty("referenceId").GetGuid();
                        using var removed = await trip.Member.DeleteAsync($"{Facts}/{id:D}");
                        removed.StatusCode.Should().Be(HttpStatusCode.NoContent);
                    }
                }

                return Answer(body);
            },
        };
        var readings = new SimulatedHomeAssistant(TimeProvider.System);
        await using var running = await OpenAsync(scripted, readings);
        trip = running;
        (await AskAsync(trip, Teach)).Answer.Should().Contain("Paracuellos");

        (await AskAsync(trip, Ask)).Answer.Should().Contain("not available").And.NotContain("Paracuellos");
        (await AskAsync(trip, Ask)).Answer.Should().Be("¿De qué vivienda?");
        readings.Reads.Should().Be(0);
    }

    private async Task<CoordinationTrip> OpenAsync(ScriptedModel model, SimulatedHomeAssistant readings)
    {
        var trip = await CoordinationTrip.StartAsync(database, model, useRealGrants: true,
            configure: services => services.AddSingleton<IHomeReadingAdapter>(readings));
        try
        {
            await using var scope = trip.CoreServices.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
            var family = (await trip.Member.GetFromJsonAsync<JsonElement>("/api/families/mine")).GetProperty("familyId").GetGuid();
            foreach (var (name, entity) in new[] { ("Paracuellos", Entity), ("Almorox", "sensor.boiler_almorox") })
            {
                var home = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), name);
                home.SetConfigured(true);
                home.SetEnabled(true);
                home.ObserveOperation("read-state", "fixture-v1", true);
                home.ReviewOperation("read-state", "fixture-v1");
                home.ObserveEntity(entity);
                home.ClassifyEntity(entity, "Utility room", "boiler", false);
                home.AssignToFamily(family);
                home.OpenToFamily(family, Guid.NewGuid(), DateTimeOffset.UtcNow);
                db.HomeAssistantConnections.Add(home);
                readings.Set(entity, "idle", null, DateTimeOffset.UtcNow.AddMinutes(-1));
            }
            await db.SaveChangesAsync();
            await trip.StartHostAsync();
            return trip;
        }
        catch
        {
            await trip.DisposeAsync();
            throw;
        }
    }

    private static async Task<(Guid Conversation, string Answer)> AskAsync(CoordinationTrip trip, string text, Guid? conversationId = null, string agent = "gecko")
    {
        using var response = await trip.Member.PostAsJsonAsync("/api/agent-requests", new { agent, text, conversationId });
        response.StatusCode.Should().Be(HttpStatusCode.Accepted, await response.Content.ReadAsStringAsync());
        var accepted = await response.Content.ReadFromJsonAsync<JsonElement>();
        var outcome = await trip.WaitForAsync(accepted.GetProperty("id").GetGuid(),
            result => result.GetProperty("status").GetString() is "completed" or "failed" or "expired");
        outcome.GetProperty("status").GetString().Should().Be("completed", outcome.ToString());
        return (accepted.GetProperty("conversationId").GetGuid(), outcome.GetProperty("answer").GetString()!);
    }

    private static string[] Results(JsonElement body) => body.GetProperty("messages").EnumerateArray()
        .Where(message => message.GetProperty("role").GetString() == "tool")
        .Select(message => JsonSerializer.Deserialize<string>(message.GetProperty("content").GetString()!)!)
        .ToArray();

    private static HttpResponseMessage Answer(JsonElement body)
    {
        var model = body.GetProperty("model").GetString()!;
        var text = body.GetProperty("messages").EnumerateArray().Last(message => message.GetProperty("role").GetString() == "user")
            .GetProperty("content").GetString()!;
        var tools = body.GetProperty("tools").EnumerateArray().Select(tool => tool.GetProperty("function").GetProperty("name").GetString());
        var results = Results(body);
        if (text.StartsWith('{'))
        {
            var context = JsonSerializer.Deserialize<JsonElement>(text);
            if (context.TryGetProperty("earlierQuestions", out var history))
                history.EnumerateArray().Should().NotContain(question => question.GetString() == Teach);
            text = context.GetProperty("currentRequest").GetString()!;
        }
        if (tools.Contains(ToolNames.AskSpecialist))
        {
            if (results.Length == 0)
                return ScriptedModel.ToolCalls(model, [(ToolNames.AskSpecialist, JsonSerializer.Serialize(new { agent = "gecko", question = text }))]);
            if (results.Length == 1)
            {
                var key = Regex.Match(results[0], @"Key: (d[0-9a-f]{32})").Groups[1].Value;
                key.Should().NotBeEmpty();
                return ScriptedModel.ToolCalls(model, [(ToolNames.ReadSpecialistResult, JsonSerializer.Serialize(new { key }))]);
            }
            return ScriptedModel.Text(model, results[^1]["Result from gecko (home): ".Length..]);
        }

        var teaching = text == Teach;
        if (results.Length == 0)
        {
            var tool = teaching ? Remember : Recall;
            return tools.Contains(tool) ? ScriptedModel.ToolCalls(model, [(tool, "{}")])
                : ScriptedModel.Text(model, "No remembered reference tool was supplied.");
        }

        if (teaching)
        {
            var receipt = JsonSerializer.Deserialize<JsonElement>(results.Single());
            return ScriptedModel.Text(model, receipt.GetProperty("status").GetString() == "remembered"
                ? $"Recordaré la caldera de {receipt.GetProperty("home").GetString()} solo para ti."
                : receipt.GetProperty("status").GetString()!);
        }
        if (results.Length > 1)
            return ScriptedModel.Text(model, results[^1]);
        var fact = JsonSerializer.Deserialize<JsonElement>(results[0]);
        if (fact.GetProperty("status").GetString() != "found")
            return ScriptedModel.Text(model, "¿De qué vivienda?");

        return ScriptedModel.ToolCalls(model, [(ToolNames.ReadHome, JsonSerializer.Serialize(new
        {
            rememberedReferenceId = fact.GetProperty("referenceId").GetGuid(),
        }))]);
    }
}
