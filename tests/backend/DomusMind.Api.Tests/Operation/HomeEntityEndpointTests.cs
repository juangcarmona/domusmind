using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeEntityEndpointTests
{
    private const string Entity = "sensor.study_temperature";

    [Fact]
    public async Task Classification_admits_the_read_and_restriction_withdraws_it()
    {
        await using var host = await StartAsync(FakeMembers.ManagerUser);
        var home = await PrepareAsync(host);
        using var client = host.WorkClient();

        var initial = await ReadAsync(host);
        initial.Outcome.Should().Be(HomeReadOutcome.Unavailable);
        var route = EntityRoute(FakeMembers.FamilyId, home.Id, Entity);
        var classified = await client.PutAsJsonAsync(route + "/classification",
            new { room = " Study ", kind = "temperature", securityDevice = false, expectedRevision = home.Revision });
        classified.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var reading = await ReadAsync(host);
        reading.Outcome.Should().Be(HomeReadOutcome.Available);
        reading.Reading!.Source.Should().Be(Entity);
        reading.Reading.Value.Should().Be("19.5");

        var listed = await client.GetFromJsonAsync<JsonElement>($"/api/families/{FakeMembers.FamilyId}/homes/");
        var current = listed.GetProperty("homes")[0].GetProperty("revision").GetInt64();
        current.Should().BeGreaterThan(home.Revision);
        var restricted = await client.PutAsJsonAsync(route + "/restriction", new { restricted = true, expectedRevision = current });
        restricted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ReadAsync(host)).Outcome.Should().Be(HomeReadOutcome.Unavailable);

        var stale = await client.PutAsJsonAsync(route + "/restriction", new { restricted = false, expectedRevision = current });
        stale.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await stale.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString().Should().Be("home_revision_changed");
        (await ReadAsync(host)).Outcome.Should().Be(HomeReadOutcome.Unavailable);
    }

    [Fact]
    public async Task Classification_does_not_review_a_missing_read_capability()
    {
        await using var host = await StartAsync(FakeMembers.ManagerUser);
        var home = await PrepareAsync(host, grantRead: false);
        using var client = host.WorkClient();

        var response = await client.PutAsJsonAsync(EntityRoute(FakeMembers.FamilyId, home.Id, Entity) + "/classification",
            new { room = "Study", kind = "temperature", securityDevice = false, expectedRevision = home.Revision });
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ReadAsync(host)).Outcome.Should().Be(HomeReadOutcome.Unavailable);
    }

    [Fact]
    public async Task Manager_of_another_household_cannot_mutate_the_connection()
    {
        await using var host = await StartAsync(FakeMembers.StrangerUser);
        var home = await PrepareAsync(host);
        using var client = host.WorkClient();

        var response = await client.PutAsJsonAsync(EntityRoute(FakeMembers.OtherFamilyId, home.Id, Entity) + "/restriction",
            new { restricted = true, expectedRevision = home.Revision });
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Linked_member_without_manager_authority_cannot_mutate_the_connection()
    {
        await using var host = await StartAsync(FakeMembers.AdultUser);
        var home = await PrepareAsync(host);
        using var client = host.WorkClient();

        var response = await client.PutAsJsonAsync(EntityRoute(FakeMembers.FamilyId, home.Id, Entity) + "/restriction",
            new { restricted = true, expectedRevision = home.Revision });
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Unknown_entity_cannot_be_classified_and_an_explicit_restriction_is_required()
    {
        await using var host = await StartAsync(FakeMembers.ManagerUser);
        var home = await PrepareAsync(host);
        using var client = host.WorkClient();

        var unknown = await client.PutAsJsonAsync(EntityRoute(FakeMembers.FamilyId, home.Id, "sensor.unknown") + "/classification",
            new { room = "Study", kind = "temperature", securityDevice = false, expectedRevision = home.Revision });
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var omitted = await client.PutAsJsonAsync(EntityRoute(FakeMembers.FamilyId, home.Id, Entity) + "/restriction",
            new { expectedRevision = home.Revision });
        omitted.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static Task<NodeEndpointHost> StartAsync(Guid userId) => NodeEndpointHost.StartAsync(configure: services =>
    {
        services.AddSingleton<ICurrentUser>(new SignedInUser(userId));
        services.AddSingleton<IHomeMembers>(new FakeMembers());
        services.AddSingleton<IHomeReadingAdapter>(sp =>
        {
            var time = sp.GetRequiredService<TimeProvider>();
            var simulated = new SimulatedHomeAssistant(time);
            simulated.Set(Entity, "19.5", "°C", time.GetUtcNow().AddMinutes(-4));
            return simulated;
        });
    });

    private static async Task<HomeAssistantConnection> PrepareAsync(NodeEndpointHost host, bool grantRead = true)
    {
        var connection = HomeSeed.Ready();
        connection.ObserveEntity(Entity);
        if (!grantRead) connection.RevokeOperation("read-state");
        await using var db = host.NewContext();
        db.HomeAssistantConnections.Add(connection);
        await db.SaveChangesAsync();
        return connection;
    }

    private static async Task<HomeReadAnswer> ReadAsync(NodeEndpointHost host)
    {
        await using var scope = host.App.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IHomeConversations>().ReadAsync(
            new HomeAsker(FakeMembers.FamilyId, FakeMembers.AdultUser, HomeChannel.WebChats),
            new HomeReadQuestion("Study", "temperature"), CancellationToken.None);
    }

    private static string EntityRoute(Guid familyId, Guid homeId, string entity) => $"/api/families/{familyId}/homes/{homeId}/entities/{entity}";

    private sealed class SignedInUser(Guid userId) : ICurrentUser
    {
        public Guid? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public IReadOnlyCollection<string> Roles => [];
    }
}
