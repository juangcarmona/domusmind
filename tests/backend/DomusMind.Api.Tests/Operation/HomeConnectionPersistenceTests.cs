using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeConnectionPersistenceTests
{
    [Fact]
    public async Task Revoking_one_connection_blocks_its_reviewed_operation_after_reload()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var first = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "North home");
        var second = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "South home");
        foreach (var connection in new[] { first, second })
        {
            connection.SetConfigured(true);
            connection.SetEnabled(true);
            connection.ReviewOperation("read-state", "v1");
            connection.ObserveOperation("read-state", "v1", true);
            fixture.Db.HomeAssistantConnections.Add(connection);
        }
        await fixture.Db.SaveChangesAsync();
        await using (var db = fixture.Fresh())
        {
            var connection = await db.HomeAssistantConnections.Include(x => x.Operations).SingleAsync(x => x.Id == first.Id);
            connection.RevokeOperation("read-state");
            await db.SaveChangesAsync();
        }
        await using (var db = fixture.Fresh())
        {
            var connections = await db.HomeAssistantConnections.Include(x => x.Operations).ToListAsync();
            Assert.False(connections.Single(x => x.Id == first.Id).CanUse("read-state"));
            Assert.True(connections.Single(x => x.Id == second.Id).CanUse("read-state"));
        }
    }

    [Fact]
    public void Changed_or_unreviewed_operation_is_refused()
    {
        var connection = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "North home");
        connection.SetConfigured(true);
        connection.SetEnabled(true);
        connection.ObserveOperation("read-state", "v1", true);
        Assert.False(connection.CanUse("read-state"));
        connection.ReviewOperation("read-state", "v1");
        Assert.True(connection.CanUse("read-state"));
        connection.ObserveOperation("read-state", "v2", true);
        Assert.False(connection.CanUse("read-state"));
    }
}
