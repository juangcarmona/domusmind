using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Operation;

/// <summary>
/// Slice 4, Chats: the home is read through the typed agent tool of #450. The core derives the member from the stored
/// request, checks the tool allowlist and the live lease, and never takes a member, household or home from the agent.
/// </summary>
public sealed class HomeAgentToolTests
{
    private const string ReadPath = "/api/agent/home/read";

    private sealed class Authority(Guid user, params string[] tools) : IAgentAuthority
    {
        public Task<AgentDerivation> DeriveAsync(WorkTokenSubject? subject, CancellationToken cancellationToken)
        {
            var grant = new RequestGrant(subject!.ItemId, user, tools.ToHashSet());
            return Task.FromResult(AgentDerivation.Allowed(new AgentPrincipal(subject.ItemId, subject.Generation, subject.ItemId, "owl", user, grant, tools.ToHashSet())));
        }
    }

    private sealed class Households : IUserFamilyAccessReader
    {
        public Task<Guid?> GetFamilyIdForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Guid?>(userId == FakeMembers.StrangerUser ? FakeMembers.OtherFamilyId : FakeMembers.FamilyId);
    }

    private sealed class Leases(bool current = true) : IWorkLeases
    {
        public Task<bool> IsCurrentAsync(Guid itemId, int generation, CancellationToken cancellationToken) => Task.FromResult(current);
    }

    private static async Task<NodeEndpointHost> HostAsync(Guid user, string[] tools, SimulatedHomeAssistant? simulated = null, bool leaseCurrent = true)
    {
        var host = await NodeEndpointHost.StartAsync(authority: new Authority(user, tools), configure: services =>
        {
            services.AddSingleton<IHomeMembers>(new FakeMembers());
            services.AddSingleton<IUserFamilyAccessReader>(new Households());
            services.AddSingleton<IWorkLeases>(new Leases(leaseCurrent));
            services.AddSingleton<SimulatedHomeAssistant>(sp => simulated ?? HomeSeed.Simulated(sp.GetRequiredService<TimeProvider>()));
            services.AddSingleton<IHomeReadingAdapter>(sp => sp.GetRequiredService<SimulatedHomeAssistant>());
            services.AddSingleton<IHomeActionAdapter>(sp => sp.GetRequiredService<SimulatedHomeAssistant>());
        });
        await using var scope = host.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        db.HomeAssistantConnections.Add(HomeSeed.Ready());
        await db.SaveChangesAsync();
        return host;
    }

    [Fact]
    public async Task Tool_validation_accepts_existing_maximum_length_room_and_home_names()
    {
        var name = new string('a', 200);
        var kind = new string('b', 100);
        var authority = new Authority(FakeMembers.AdultUser, ToolNames.ReadHome);
        var principal = (await authority.DeriveAsync(NodeEndpointHost.Subject, CancellationToken.None)).Principal!;
        var read = new ReadHome.Validator();
        var offer = new OfferHomeAction.Validator();

        (await read.Validate(new ReadHome.Query(principal, name, kind, name), CancellationToken.None)).IsValid.Should().BeTrue();
        (await offer.Validate(new OfferHomeAction.Command(principal, name, kind, "turn_on", name), CancellationToken.None)).IsValid.Should().BeTrue();
        (await read.Validate(new ReadHome.Query(principal, name + "a", kind, name), CancellationToken.None)).IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task An_agent_with_the_read_home_tool_reads_as_the_member_who_asked()
    {
        await using var host = await HostAsync(FakeMembers.ChildUser, [ToolNames.ReadHome]);
        using var client = host.WorkClient();

        var response = await client.PostAsJsonAsync(ReadPath, new { room = "Kitchen", kind = "temperature" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        body.GetProperty("outcome").GetString().Should().Be("Available");
        body.GetProperty("reading").GetProperty("value").GetString().Should().Be("21");
        body.GetProperty("reading").GetProperty("source").GetString().Should().Be(HomeSeed.KitchenTemperature);
    }

    [Fact]
    public async Task Catalogue_and_entity_reads_respect_home_restrictions_and_scope()
    {
        await using var host = await HostAsync(FakeMembers.AdultUser, [ToolNames.ListHomeEntities, ToolNames.ReadHome]);
        await using var scope = host.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        var aldeaclara = HomeSeed.Ready(name: "Aldeaclara");
        aldeaclara.RestrictEntity(HomeSeed.LivingRoomLight, true);
        db.HomeAssistantConnections.AddRange(aldeaclara, HomeSeed.Ready(name: "Closed", open: false),
            HomeSeed.Ready(family: FakeMembers.OtherFamilyId, name: "Other household"));
        await db.SaveChangesAsync();

        using var client = host.WorkClient();
        using var listed = await client.PostAsJsonAsync(ListAgentHomeEntities.Path, new { home = "Aldeaclara" });
        listed.StatusCode.Should().Be(HttpStatusCode.OK, await listed.Content.ReadAsStringAsync());
        var page = (await listed.Content.ReadFromJsonAsync<HomeEntitiesToolResponse>())!;
        page.Homes.Should().Equal("Aldeaclara");
        page.Entities.Select(entity => entity.EntityId).Should().BeEquivalentTo([HomeSeed.KitchenTemperature, HomeSeed.GarageDoor]);

        using var read = await client.PostAsJsonAsync(ReadPath, new { home = "Aldeaclara", entityId = HomeSeed.KitchenTemperature });
        read.EnsureSuccessStatusCode();
        (await read.Content.ReadFromJsonAsync<HomeReadToolResponse>())!.Reading!.Home.Should().Be("Aldeaclara");

        using var ambiguous = await client.PostAsJsonAsync(ReadPath, new { entityId = HomeSeed.KitchenTemperature });
        ambiguous.EnsureSuccessStatusCode();
        (await ambiguous.Content.ReadFromJsonAsync<HomeReadToolResponse>())!.Homes.Should().BeEquivalentTo("Aldeaclara", "Main house");

        using var all = await client.PostAsJsonAsync(ListAgentHomeEntities.Path, new { });
        all.EnsureSuccessStatusCode();
        (await all.Content.ReadFromJsonAsync<HomeEntitiesToolResponse>())!.Homes.Should().Equal("Aldeaclara", "Main house");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Setup_inspection_is_scoped_to_the_manager_and_does_not_classify(bool manager)
    {
        const string thermostat = "climate.living_room_thermostat";
        await using var host = await HostAsync(manager ? FakeMembers.ManagerUser : FakeMembers.AdultUser, [ToolNames.InspectHomeSetup]);
        await using var scope = host.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        var main = await db.HomeAssistantConnections.Include(home => home.Entities).Include(home => home.Operations).SingleAsync();
        main.ObserveEntity(thermostat);
        main.RevokeOperation("call-service");
        var other = HomeSeed.Ready(family: FakeMembers.OtherFamilyId);
        other.ObserveEntity("climate.other_family");
        db.HomeAssistantConnections.Add(other);
        await db.SaveChangesAsync();

        using var client = host.WorkClient();
        using var response = await client.PostAsJsonAsync(InspectAgentHomeSetup.Path,
            new { home = "Main house", room = "Salón", domain = "climate", verb = "turn_off" });
        response.StatusCode.Should().Be(manager ? HttpStatusCode.OK : HttpStatusCode.Forbidden);
        if (!manager) return;

        var report = (await response.Content.ReadFromJsonAsync<HomeSetupToolResponse>())!;
        var result = report.Entities.Should().ContainSingle().Subject;
        result.EntityId.Should().Be(thermostat);
        result.Room.Should().BeNull();
        result.ReadingStatus.Should().Be("Unclassified");
        result.ActionStatus.Should().Be("Action service requires review or verification");
        result.ReviewPath.Should().Be($"/homes/{main.HomeId:D}/manage?connection={main.Id:D}&entity={thermostat}&room=Sal%C3%B3n&kind=thermostat");
        using var dbCheck = host.App.Services.CreateScope();
        var check = dbCheck.ServiceProvider.GetRequiredService<OperationDbContext>();
        var saved = await check.HomeAssistantConnections.Include(home => home.Entities).SingleAsync(home => home.Id == main.Id);
        saved.Entities.Single(entity => entity.EntityId == thermostat).Classified.Should().BeFalse();
    }

    [Fact]
    public async Task Exact_entity_action_only_prepares_an_offer_for_the_selected_home()
    {
        var simulated = HomeSeed.Simulated(TimeProvider.System);
        await using var host = await HostAsync(FakeMembers.AdultUser, [ToolNames.OfferHomeAction], simulated);
        using var client = host.WorkClient();
        using var response = await client.PostAsJsonAsync("/api/agent/home/offer",
            new { home = "Main house", entityId = HomeSeed.LivingRoomLight, verb = "turn_off" });

        response.EnsureSuccessStatusCode();
        var offer = (await response.Content.ReadFromJsonAsync<HomeActionToolResponse>())!;
        offer.Status.Should().Be("Offered");
        offer.Description.Should().Contain("Main house").And.Contain(HomeSeed.LivingRoomLight);
        simulated.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task An_agent_without_the_tool_is_refused_and_the_home_is_not_called()
    {
        var simulated = new SimulatedHomeAssistant(TimeProvider.System);
        await using var host = await HostAsync(FakeMembers.AdultUser, [ToolNames.SearchKnowledge], simulated);
        using var client = host.WorkClient();

        var response = await client.PostAsJsonAsync(ReadPath, new { room = "Kitchen", kind = "temperature" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        simulated.Reads.Should().Be(0);
    }

    [Fact]
    public async Task A_finished_request_cannot_read_the_home()
    {
        var simulated = new SimulatedHomeAssistant(TimeProvider.System);
        await using var host = await HostAsync(FakeMembers.AdultUser, [ToolNames.ReadHome], simulated, leaseCurrent: false);
        using var client = host.WorkClient();

        var response = await client.PostAsJsonAsync(ReadPath, new { room = "Kitchen", kind = "temperature" });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        simulated.Reads.Should().Be(0);
    }

    [Fact]
    public async Task A_member_of_another_household_gets_nothing_from_this_home()
    {
        await using var host = await HostAsync(FakeMembers.StrangerUser, [ToolNames.ReadHome]);
        using var client = host.WorkClient();

        var response = await client.PostAsJsonAsync(ReadPath, new { room = "Kitchen", kind = "temperature" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("outcome").GetString().Should().Be("Unavailable");
    }

    [Fact]
    public async Task The_tool_body_has_no_member_household_or_home_identity_to_trust()
    {
        await using var host = await HostAsync(FakeMembers.StrangerUser, [ToolNames.ReadHome]);
        using var client = host.WorkClient();

        // A smuggled household or user in the body is ignored: the stranger still reads nothing of the other household.
        var response = await client.PostAsJsonAsync(ReadPath, new { room = "Kitchen", kind = "temperature", familyId = FakeMembers.FamilyId, userId = FakeMembers.AdultUser });

        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("outcome").GetString().Should().Be("Unavailable");
    }

    private const string OfferPath = "/api/agent/home/offer";

    [Fact]
    public async Task An_agent_with_the_offer_tool_prepares_an_action_for_the_member_and_nothing_is_sent()
    {
        var simulated = HomeSeed.Simulated(TimeProvider.System);
        await using var host = await HostAsync(FakeMembers.ChildUser, [ToolNames.OfferHomeAction], simulated);
        using var client = host.WorkClient();

        var response = await client.PostAsJsonAsync(OfferPath, new { room = "Living room", kind = "light", verb = "turn_off" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        body.GetProperty("status").GetString().Should().Be("Offered");
        body.GetProperty("code").GetString().Should().MatchRegex("^[0-9a-f]{16}$");
        simulated.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task An_agent_without_the_offer_tool_cannot_prepare_an_action()
    {
        await using var host = await HostAsync(FakeMembers.AdultUser, [ToolNames.ReadHome]);
        using var client = host.WorkClient();

        var response = await client.PostAsJsonAsync(OfferPath, new { room = "Living room", kind = "light", verb = "turn_off" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task The_agent_route_group_has_no_way_to_confirm()
    {
        await using var host = await HostAsync(FakeMembers.AdultUser, [ToolNames.OfferHomeAction, ToolNames.ReadHome]);
        using var client = host.WorkClient();
        var offer = JsonDocument.Parse(await (await client.PostAsJsonAsync(OfferPath, new { room = "Living room", kind = "light", verb = "turn_off" })).Content.ReadAsStringAsync()).RootElement.GetProperty("code").GetString();

        foreach (var path in new[] { $"/api/agent/home/confirm/{offer}", $"/api/agent/home/action-offers/{offer}/confirm", $"/api/home/action-offers/{offer}/confirm" })
            (await client.PostAsync(path, null)).StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.Unauthorized, HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task An_agent_asking_for_a_security_device_gets_an_offer_only_for_an_adult_and_a_child_is_refused()
    {
        await using var childHost = await HostAsync(FakeMembers.ChildUser, [ToolNames.OfferHomeAction]);
        using var child = childHost.WorkClient();
        var refused = await child.PostAsJsonAsync(OfferPath, new { room = "Garage", kind = "door", verb = "open" });
        JsonDocument.Parse(await refused.Content.ReadAsStringAsync()).RootElement.GetProperty("status").GetString().Should().Be("SecurityOnlyForAdults");

        await using var adultHost = await HostAsync(FakeMembers.AdultUser, [ToolNames.OfferHomeAction]);
        using var adult = adultHost.WorkClient();
        var offered = await adult.PostAsJsonAsync(OfferPath, new { room = "Garage", kind = "door", verb = "open" });
        JsonDocument.Parse(await offered.Content.ReadAsStringAsync()).RootElement.GetProperty("status").GetString().Should().Be("Offered");
    }
}
