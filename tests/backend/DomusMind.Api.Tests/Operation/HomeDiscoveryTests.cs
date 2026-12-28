using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeDiscoveryTests
{
    [Fact]
    public async Task Discovery_is_connection_scoped_and_unclassified_until_manager_classifies()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var north = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "North home");
        north.SetConfigured(true);
        var south = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "South home");
        fixture.Db.HomeAssistantConnections.AddRange(north, south);
        await fixture.Db.SaveChangesAsync();
        await new HomeDiscoveryService(fixture.Db, new SimulatedDiscovery()).DiscoverAsync(north.Id, CancellationToken.None);
        await using (var db = fixture.Fresh())
        {
            var first = await db.HomeAssistantConnections.Include(x => x.Entities).SingleAsync(x => x.Id == north.Id);
            Assert.Single(first.Entities);
            Assert.False(first.Entities.Single().Classified);
            Assert.Equal("Unclassified", first.Coverage.Single().Reason);
            Assert.Empty((await db.HomeAssistantConnections.Include(x => x.Entities).SingleAsync(x => x.Id == south.Id)).Entities);
            first.ClassifyEntity("sensor.kitchen_temperature", "Kitchen", "temperature", false);
            await db.SaveChangesAsync();
        }
        await using (var db = fixture.Fresh())
        {
            var first = await db.HomeAssistantConnections.Include(x => x.Entities).SingleAsync(x => x.Id == north.Id);
            Assert.True(first.Entities.Single().Classified);
            Assert.Equal("Connection disabled", first.Coverage.Single().Reason);
            first.SetEnabled(true);
            first.ObserveOperation("read-state", "v1", true);
            first.ReviewOperation("read-state", "v1");
            Assert.True(first.Coverage.Single().Readable);
            first.RestrictEntity("sensor.kitchen_temperature", true);
            Assert.Equal("Restricted", first.Coverage.Single().Reason);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Restriction_survives_reload()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var connection = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "North home");
        connection.SetConfigured(true);
        connection.SetEnabled(true);
        connection.ObserveEntity("camera.entry");
        connection.ClassifyEntity("camera.entry", "Entry", "camera", true);
        connection.RestrictEntity("camera.entry", true);
        fixture.Db.HomeAssistantConnections.Add(connection);
        await fixture.Db.SaveChangesAsync();
        await using var db = fixture.Fresh();
        var restored = await db.HomeAssistantConnections.Include(x => x.Entities).SingleAsync(x => x.Id == connection.Id);
        Assert.True(restored.Entities.Single().SecurityDevice);
        Assert.Equal("Restricted", restored.Coverage.Single().Reason);
    }

    [Fact]
    public async Task Rediscovery_preserves_classification_and_marks_missing_entity_unavailable()
    {
        var connection = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "North home");
        connection.ObserveEntity("sensor.kitchen_temperature");
        connection.ClassifyEntity("sensor.kitchen_temperature", "Kitchen", "temperature", false);
        connection.ObserveEntities([]);
        Assert.Equal("Not discovered", connection.Coverage.Single().Reason);
        connection.ObserveEntities(["sensor.kitchen_temperature"]);
        Assert.True(connection.Entities.Single().Classified);
    }

    private sealed class SimulatedDiscovery : IHomeDiscoveryAdapter
    {
        public Task<IReadOnlyCollection<string>> DiscoverAsync(Guid connectionId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyCollection<string>>(["sensor.kitchen_temperature"]);
    }
}
