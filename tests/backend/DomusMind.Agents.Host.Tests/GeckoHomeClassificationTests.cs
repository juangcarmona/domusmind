using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Agents.Host.Tests;

public sealed class GeckoHomeClassificationTests(AgentsDatabase database) : IClassFixture<AgentsDatabase>
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task One_confirmation_applies_the_reviewed_classification_in_both_homes(bool areasReviewed, bool registryChanges)
    {
        var registry = new Registry();
        var model = new ScriptedModel { ChatScript = (body, _) => Task.FromResult(Answer(body)) };
        var readings = new SimulatedHomeAssistant(TimeProvider.System);
        await using var trip = await CoordinationTrip.StartAsync(database, model, useRealGrants: true, configure: services =>
        {
            services.AddSingleton<IHomeReadingAdapter>(readings);
            services.AddSingleton<IHomeAreaPreviewAdapter>(registry);
            services.AddSingleton<IHomeDeviceClassReader>(registry);
        });
        await SeedAsync(trip, areasReviewed);
        using var request = await trip.Member.PostAsJsonAsync("/api/agent-requests",
            new { agent = "gecko", text = "Prepara la clasificación por lotes de Puertoluna y Aldeaclara." });
        request.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var id = (await request.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var proposal = $"/api/home/classification-offers/{id}";
        (await trip.Member.GetAsync(proposal)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        await trip.StartHostAsync();
        var outcome = await trip.WaitForAsync(id, result => result.GetProperty("status").GetString() is "completed" or "failed" or "expired");
        outcome.GetProperty("status").GetString().Should().Be("completed", outcome.ToString());

        var review = await trip.Member.GetFromJsonAsync<JsonElement>(proposal);
        review.GetProperty("canConfirm").GetBoolean().Should().Be(areasReviewed);
        var homes = review.GetProperty("homes").EnumerateArray().ToArray();
        homes.Select(home => home.GetProperty("home").GetString()).Should().Equal("Puertoluna", "Aldeaclara");
        homes[0].GetProperty("rows")[0].GetProperty("kind").GetString().Should().Be("temperature");
        homes[1].GetProperty("status").GetString().Should().Be(areasReviewed ? "Ready" : "AreaReviewRequired");
        (await ClassifiedAsync(trip)).Should().BeEmpty();

        registry.MoveThermostat = registryChanges;
        var expected = areasReviewed && !registryChanges ? HttpStatusCode.OK : HttpStatusCode.Conflict;
        (await trip.Member.PostAsync(proposal + "/confirm", null)).StatusCode.Should().Be(expected);
        if (expected == HttpStatusCode.OK)
        {
            (await ClassifiedAsync(trip)).Should().BeEquivalentTo(["sensor.temperature", "climate.thermostat"]);
            (await trip.Member.PostAsync(proposal + "/confirm", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        }
        else (await ClassifiedAsync(trip)).Should().BeEmpty();
        readings.Reads.Should().Be(0);
        readings.Sent.Should().BeEmpty();
    }

    private static async Task SeedAsync(CoordinationTrip trip, bool areasReviewed)
    {
        await using var connection = new NpgsqlConnection(trip.CoreConnection);
        await connection.OpenAsync();
        await using var query = new NpgsqlCommand("SELECT family_id FROM family.family_members WHERE auth_user_id IS NOT NULL", connection);
        var family = (Guid)(await query.ExecuteScalarAsync())!;
        await using var scope = trip.CoreServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        foreach (var (name, entity, reviewed) in new[]
        {
            ("Puertoluna", "sensor.temperature", true), ("Aldeaclara", "climate.thermostat", areasReviewed),
        })
        {
            var home = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), name);
            home.SetConfigured(true);
            home.SetEnabled(true);
            home.AssignToFamily(family);
            if (reviewed)
            {
                home.ObserveOperation(ReviewHomeAreas.Operation, ReviewHomeAreas.Definition, verified: false);
                home.ReviewOperation(ReviewHomeAreas.Operation, ReviewHomeAreas.Definition);
            }
            home.ObserveOperation(HomeOperatorChanges.Catalogue, HomeOperatorChanges.CatalogueDefinition, verified: true);
            home.ReviewOperation(HomeOperatorChanges.Catalogue, HomeOperatorChanges.CatalogueDefinition);
            home.ObserveEntity(entity);
            home.ObserveEntity("switch.unknown_relay");
            db.HomeAssistantConnections.Add(home);
        }
        await db.SaveChangesAsync();
    }

    private static async Task<string[]> ClassifiedAsync(CoordinationTrip trip)
    {
        await using var scope = trip.CoreServices.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        return await db.HomeAssistantEntities.AsNoTracking().Where(entity => entity.Classified).Select(entity => entity.EntityId).ToArrayAsync();
    }

    private static HttpResponseMessage Answer(JsonElement request)
    {
        var model = request.GetProperty("model").GetString()!;
        var messages = request.GetProperty("messages").EnumerateArray().ToArray();
        if (!messages.Any(message => message.GetProperty("role").GetString() == "tool"))
        {
            request.GetProperty("tools").EnumerateArray().Should().Contain(tool =>
                tool.GetProperty("function").GetProperty("name").GetString() == ToolNames.ProposeHomeClassification);
            return ScriptedModel.ToolCalls(model, [(ToolNames.ProposeHomeClassification, """{"homes":["Puertoluna","Aldeaclara"]}""")]);
        }
        return ScriptedModel.Text(model, "Revisa las clasificaciones en Chats.");
    }

    private sealed class Registry : IHomeAreaPreviewAdapter, IHomeDeviceClassReader
    {
        public bool MoveThermostat { get; set; }
        public Task<IReadOnlyDictionary<string, string>> ReadDeviceClassesAsync(Guid connectionId, IReadOnlySet<string> candidateIds,
            CancellationToken cancellationToken)
        {
            candidateIds.Should().BeEquivalentTo(["sensor.temperature"]);
            return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string> { ["sensor.temperature"] = "temperature" });
        }
        public Task<IReadOnlyDictionary<string, HomeAreaRegistryEntry>> ListAreaAssignmentsAsync(Guid connectionId,
            IReadOnlySet<string> candidateIds, bool includeLabels, CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<string, HomeAreaRegistryEntry> entries = candidateIds.ToDictionary(id => id,
                id => id == "sensor.temperature" ? new HomeAreaRegistryEntry("Estudio")
                    : new HomeAreaRegistryEntry(MoveThermostat ? "Despacho" : "Salón"));
            return Task.FromResult(entries);
        }
    }
}
