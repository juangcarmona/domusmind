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
using Npgsql;

namespace DomusMind.Agents.Host.Tests;

public sealed class GeckoRoundTripTests(AgentsDatabase database) : IClassFixture<AgentsDatabase>
{
    [Theory]
    [InlineData("gecko", "Aldeaclara", "17")]
    [InlineData("owl", "Puertoluna", "22")]
    public async Task Chats_can_select_Gecko_or_delegate_to_it_from_Owl(string agent, string home, string value)
    {
        var model = new ScriptedModel { ChatScript = (body, _) => Task.FromResult(Answer(body, home)) };
        var readings = new SimulatedHomeAssistant(TimeProvider.System);
        await using var trip = await CoordinationTrip.StartAsync(database, model, useRealGrants: true,
            configure: services => services.AddSingleton<IHomeReadingAdapter>(readings));
        await SeedHomesAsync(trip, readings);

        using var post = await trip.Member.PostAsJsonAsync("/api/agent-requests",
            new { agent, text = $"¿Qué temperatura hace en el Salón de {home}?" });
        post.StatusCode.Should().Be(HttpStatusCode.Accepted, await post.Content.ReadAsStringAsync());
        var id = (await post.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await trip.StartHostAsync();

        var outcome = await trip.WaitForAsync(id, result => result.GetProperty("status").GetString() is "completed" or "failed" or "expired");
        outcome.GetProperty("status").GetString().Should().Be("completed", outcome.ToString());
        outcome.GetProperty("answer").GetString().Should().Contain(home).And.Contain(value + " °C");
        readings.Reads.Should().Be(1);
        var parts = outcome.GetProperty("contributions").EnumerateArray().ToArray();
        if (agent == "owl")
        {
            parts.Should().ContainSingle();
            parts[0].GetProperty("agent").GetString().Should().Be("gecko");
            parts[0].GetProperty("part").GetString().Should().Be("home");
            parts[0].GetProperty("status").GetString().Should().Be("completed");
        }
        else
            parts.Should().BeEmpty();
    }

    [Fact]
    public async Task Gecko_prepares_a_review_link_when_the_thermostat_is_not_classified()
    {
        const string homeName = "Puertoluna";
        const string thermostat = "climate.thermostat";
        var model = new ScriptedModel { ChatScript = (body, _) => Task.FromResult(SetupAnswer(body)) };
        var readings = new SimulatedHomeAssistant(TimeProvider.System);
        await using var trip = await CoordinationTrip.StartAsync(database, model, useRealGrants: true,
            configure: services =>
            {
                services.AddSingleton<IHomeReadingAdapter>(readings);
                services.AddSingleton<IHomeActionAdapter>(sp => sp.GetRequiredService<HomeAssistantReadTransport>());
            });
        await SeedHomesAsync(trip, readings);
        await using (var scope = trip.CoreServices.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
            var home = await db.HomeAssistantConnections.Include(connection => connection.Entities)
                .SingleAsync(connection => connection.Name == homeName);
            home.ObserveEntity(thermostat);
            await db.SaveChangesAsync();
        }

        using var post = await trip.Member.PostAsJsonAsync("/api/agent-requests",
            new { agent = "gecko", text = "Apaga el termostato del Salón de Puertoluna." });
        post.StatusCode.Should().Be(HttpStatusCode.Accepted, await post.Content.ReadAsStringAsync());
        var id = (await post.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await trip.StartHostAsync();
        var outcome = await trip.WaitForAsync(id, result => result.GetProperty("status").GetString() is "completed" or "failed" or "expired");
        outcome.GetProperty("status").GetString().Should().Be("completed", outcome.ToString());
        outcome.GetProperty("answer").GetString().Should().Contain("entity=" + thermostat + "&room=Sal%C3%B3n&kind=thermostat");
        readings.Reads.Should().Be(0);
        readings.Sent.Should().BeEmpty();

        static HttpResponseMessage SetupAnswer(JsonElement request)
        {
            var model = request.GetProperty("model").GetString()!;
            var results = request.GetProperty("messages").EnumerateArray()
                .Where(message => message.GetProperty("role").GetString() == "tool")
                .Select(message => JsonSerializer.Deserialize<string>(message.GetProperty("content").GetString()!)!).ToArray();
            if (results.Length == 0)
                return ScriptedModel.ToolCalls(model, [(ToolNames.InspectHomeSetup,
                    """{"home":"Puertoluna","domain":"climate","room":"Salón","verb":"turn_off"}""")]);

            var entity = JsonSerializer.Deserialize<HomeSetupToolResponse>(results.Single())!.Entities.Single();
            entity.ReadingStatus.Should().Be("Unclassified");
            entity.ActionStatus.Should().Be("Action unsupported by DomusMind");
            return ScriptedModel.Text(model, "Encontré el termostato. Revisa la clasificación.\n" + entity.ReviewPath);
        }
    }

    private static async Task SeedHomesAsync(CoordinationTrip trip, SimulatedHomeAssistant readings)
    {
        await using var connection = new NpgsqlConnection(trip.CoreConnection);
        await connection.OpenAsync();
        await using var query = new NpgsqlCommand("SELECT family_id FROM family.family_members WHERE auth_user_id IS NOT NULL", connection);
        var family = (Guid)(await query.ExecuteScalarAsync())!;
        await using var scope = trip.CoreServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        foreach (var (name, temperature) in new[] { ("Puertoluna", "22"), ("Aldeaclara", "17") })
        {
            var entity = "sensor.salon_" + name.ToLowerInvariant();
            var home = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), name);
            home.SetConfigured(true);
            home.SetEnabled(true);
            home.ObserveOperation("read-state", "fixture-v1", true);
            home.ReviewOperation("read-state", "fixture-v1");
            home.ObserveEntity(entity);
            home.ClassifyEntity(entity, "Salón", "temperature", false);
            home.AssignToFamily(family);
            home.OpenToFamily(family, Guid.NewGuid(), DateTimeOffset.UtcNow);
            db.HomeAssistantConnections.Add(home);
            readings.Set(entity, temperature, "°C", DateTimeOffset.UtcNow.AddMinutes(-1));
        }
        await db.SaveChangesAsync();
    }

    private static HttpResponseMessage Answer(JsonElement request, string home)
    {
        var model = request.GetProperty("model").GetString()!;
        var tools = request.GetProperty("tools").EnumerateArray().Select(tool => tool.GetProperty("function")).ToArray();
        var results = request.GetProperty("messages").EnumerateArray()
            .Where(message => message.GetProperty("role").GetString() == "tool")
            .Select(message => JsonSerializer.Deserialize<string>(message.GetProperty("content").GetString()!)!).ToArray();

        var owl = tools.FirstOrDefault(tool => tool.GetProperty("name").GetString() == ToolNames.AskSpecialist);
        if (owl.ValueKind != JsonValueKind.Undefined)
        {
            owl.GetProperty("description").GetString().Should().Contain("gecko (Home Assistant");
            if (results.Length == 0)
                return ScriptedModel.ToolCalls(model, [(ToolNames.AskSpecialist,
                    JsonSerializer.Serialize(new { agent = "gecko", question = "Temperatura del Salón de " + home }))]);
            if (results.Length == 1)
            {
                var key = Regex.Match(results[0], @"Key: (d[0-9a-f]{32})").Groups[1].Value;
                key.Should().NotBeEmpty();
                return ScriptedModel.ToolCalls(model, [(ToolNames.ReadSpecialistResult, JsonSerializer.Serialize(new { key }))]);
            }

            return ScriptedModel.Text(model, results[^1]);
        }

        if (results.Length == 0)
            return ScriptedModel.ToolCalls(model, [(ToolNames.ListHomeEntities, JsonSerializer.Serialize(new { home }))]);
        if (results.Length == 1)
        {
            var page = JsonSerializer.Deserialize<HomeEntitiesToolResponse>(results[0])!;
            page.Homes.Should().Equal(home);
            var entityId = page.Entities.Single().EntityId;
            return ScriptedModel.ToolCalls(model, [(ToolNames.ReadHome, JsonSerializer.Serialize(new { home, entityId }))]);
        }

        return ScriptedModel.Text(model, results[^1]);
    }
}
