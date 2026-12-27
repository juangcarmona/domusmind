using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeAreasPreviewTests
{
    [Fact]
    public void Resolves_entity_device_and_parent_areas_without_guessing_or_exporting_extra_entities()
    {
        using var areas = JsonDocument.Parse("""
            [{"area_id":"study","name":"Study","icon":"ignored"},{"area_id":"hall","name":"Hall"}]
            """);
        using var devices = JsonDocument.Parse("""
            [{"id":"parent","area_id":"hall"},{"id":"child","parent_device_id":"parent"},
             {"id":"cycle-a","parent_device_id":"cycle-b"},{"id":"cycle-b","parent_device_id":"cycle-a"},{"id":"routed","via_device_id":"parent"}]
            """);
        using var entities = JsonDocument.Parse("""
            [{"entity_id":"sensor.explicit","area_id":"study","device_id":"parent"},
             {"entity_id":"sensor.device","device_id":"parent"},
             {"entity_id":"sensor.inherited","device_id":"child"},
             {"entity_id":"sensor.cycle","device_id":"cycle-a"},
             {"entity_id":"sensor.routed","device_id":"routed"},
             {"entity_id":"sensor.unknown_area","area_id":"missing","device_id":"parent"},
             {"entity_id":"sensor.unlisted","area_id":"study"}]
            """);
        var candidates = new HashSet<string>
        {
            "sensor.explicit", "sensor.device", "sensor.inherited", "sensor.cycle", "sensor.routed", "sensor.unknown_area", "sensor.absent",
        };

        var result = HomeAssistantReadTransport.ReadAreaAssignments(areas.RootElement, devices.RootElement, entities.RootElement, candidates);

        result.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["sensor.explicit"] = "Study", ["sensor.device"] = "Hall", ["sensor.inherited"] = "Hall",
        });
    }

    [Fact]
    public async Task Rechecks_authority_and_only_previews_unclassified_present_unrestricted_entities()
    {
        var home = HomeSeed.Ready();
        home.ObserveEntities([HomeSeed.KitchenTemperature, "sensor.restricted", "sensor.new", "sensor.unknown"]);
        home.ObserveEntity("sensor.absent");
        home.ObserveEntities([HomeSeed.KitchenTemperature, "sensor.restricted", "sensor.new", "sensor.unknown"]);
        home.RestrictEntity("sensor.restricted", true);
        var token = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(token, "synthetic-token");
            var user = new SignedInUser(FakeMembers.ManagerUser);
            var members = new RevocableMembers();
            var adapter = new AreaAdapter(members);
            await using var host = await NodeEndpointHost.StartAsync(configure: services =>
            {
                services.AddSingleton<ICurrentUser>(user);
                services.AddSingleton<IHomeMembers>(members);
                services.AddSingleton<IHomeAreaPreviewAdapter>(adapter);
                services.Configure<HomeAssistantReadOptions>(options => options.Connections[home.Id.ToString("D")] =
                    new HomeAssistantReadConnection { Endpoint = "https://private-home.example.test", TokenFile = token });
            });
            await using (var context = host.NewContext())
            {
                context.HomeAssistantConnections.Add(home);
                await context.SaveChangesAsync();
            }

            using var client = host.WorkClient();
            var route = $"/api/families/{FakeMembers.FamilyId}/homes/{home.Id}/area-preview";
            (await client.GetAsync($"{route}?expectedRevision={home.Revision}")).StatusCode.Should().Be(HttpStatusCode.Conflict);

            await using (var context = host.NewContext())
            {
                var reviewed = await context.HomeAssistantConnections.SingleAsync();
                reviewed.ObserveOperation(ReviewHomeAreas.Operation, ReviewHomeAreas.Definition, false);
                reviewed.ReviewOperation(ReviewHomeAreas.Operation, ReviewHomeAreas.Definition);
                await context.SaveChangesAsync();
                home = reviewed;
            }

            user.UserId = FakeMembers.AdultUser;
            (await client.GetAsync($"{route}?expectedRevision={home.Revision}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            adapter.Requests.Should().Be(0);
            user.UserId = FakeMembers.ManagerUser;
            var response = await client.GetAsync($"{route}?expectedRevision={home.Revision}");
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Headers.CacheControl!.NoStore.Should().BeTrue();
            var preview = await response.Content.ReadFromJsonAsync<PreviewHomeAreas.Response>();
            preview!.Assignments.Should().ContainSingle().Which.Should().Be(new PreviewHomeAreas.Assignment("sensor.new", "Study", true));
            preview.Unmatched.Should().ContainSingle().Which.Should().Be("sensor.unknown");
            adapter.Candidates.Should().BeEquivalentTo("sensor.new", "sensor.unknown");

            adapter.RevokeDuringRead = true;
            (await client.GetAsync($"{route}?expectedRevision={home.Revision}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }
        finally
        {
            File.Delete(token);
        }
    }

    [Fact]
    public async Task Saves_only_confirmed_missing_rooms_on_current_review_without_classifying_devices()
    {
        var home = HomeSeed.Ready();
        home.ObserveEntities(["sensor.new", "sensor.manual", "sensor.restricted", "camera.front"]);
        home.ObserveEntity("sensor.absent");
        home.ObserveEntities(["sensor.new", "sensor.manual", "sensor.restricted", "camera.front"]);
        home.SaveSuggestedRooms(new Dictionary<string, string> { ["sensor.manual"] = "Manual room" });
        home.RestrictEntity("sensor.restricted", true);
        home.ObserveOperation(ReviewHomeAreas.Operation, ReviewHomeAreas.Definition, false);
        home.ReviewOperation(ReviewHomeAreas.Operation, ReviewHomeAreas.Definition);

        var token = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(token, "synthetic-token");
            var user = new SignedInUser(FakeMembers.ManagerUser);
            var members = new RevocableMembers();
            var adapter = new AreaAdapter(members) { IncludeOtherMappings = true };
            await using var host = await NodeEndpointHost.StartAsync(configure: services =>
            {
                services.AddSingleton<ICurrentUser>(user);
                services.AddSingleton<IHomeMembers>(members);
                services.AddSingleton<IHomeAreaPreviewAdapter>(adapter);
                services.Configure<HomeAssistantReadOptions>(options => options.Connections[home.Id.ToString("D")] =
                    new HomeAssistantReadConnection { Endpoint = "https://private-home.example.test", TokenFile = token });
            });
            await using (var context = host.NewContext())
            {
                context.HomeAssistantConnections.Add(home);
                await context.SaveChangesAsync();
            }

            using var client = host.WorkClient();
            var root = $"/api/families/{FakeMembers.FamilyId}/homes/{home.Id}";
            var preview = (await client.GetFromJsonAsync<PreviewHomeAreas.Response>(
                $"{root}/area-preview?expectedRevision={home.Revision}"))!;
            preview.Assignments.Where(assignment => assignment.CanSaveRoom).Should().ContainSingle()
                .Which.Should().Be(new PreviewHomeAreas.Assignment("sensor.new", "Study", true));
            var body = new { expectedRevision = preview.Revision, fingerprint = preview.Fingerprint };
            user.UserId = FakeMembers.AdultUser;
            (await client.PutAsJsonAsync(root + "/suggested-rooms", body)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            user.UserId = FakeMembers.ManagerUser;
            adapter.RevokeDuringRead = true;
            (await client.PutAsJsonAsync(root + "/suggested-rooms", body)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            members.Revoked = false;
            adapter.RevokeDuringRead = false;
            adapter.NewArea = "Different room";
            (await client.PutAsJsonAsync(root + "/suggested-rooms", body)).StatusCode.Should().Be(HttpStatusCode.Conflict);

            adapter.NewArea = "Study";
            (await client.PutAsJsonAsync(root + "/suggested-rooms", body)).StatusCode.Should().Be(HttpStatusCode.NoContent);
            (await client.PutAsJsonAsync(root + "/suggested-rooms", body)).StatusCode.Should().Be(HttpStatusCode.Conflict);
            await using var check = host.NewContext();
            var saved = await check.HomeAssistantConnections.Include(x => x.Entities).Include(x => x.Operations).SingleAsync();
            saved.Revision.Should().Be(home.Revision + 1);
            var devices = saved.Entities.ToDictionary(device => device.EntityId);
            devices["sensor.new"].Room.Should().Be("Study");
            devices["sensor.new"].Kind.Should().BeNull();
            devices["sensor.new"].Classified.Should().BeFalse();
            devices["sensor.new"].SecurityDevice.Should().BeFalse();
            devices["sensor.manual"].Room.Should().Be("Manual room");
            devices["sensor.restricted"].Room.Should().BeNull();
            devices["sensor.restricted"].Restricted.Should().BeTrue();
            devices["sensor.absent"].Room.Should().BeNull();
            devices["camera.front"].Room.Should().BeNull();
            saved.Coverage.Single(row => row.EntityId == "sensor.new").Readable.Should().BeFalse();
            saved.Operations.Single(operation => operation.Key == ReviewHomeAreas.Operation).Authorized.Should().BeTrue();
        }
        finally
        {
            File.Delete(token);
        }
    }

    private sealed class SignedInUser(Guid userId) : ICurrentUser
    {
        public Guid? UserId { get; set; } = userId;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public IReadOnlyCollection<string> Roles => [];
    }

    private sealed class RevocableMembers : IHomeMembers
    {
        private readonly FakeMembers members = new();
        public bool Revoked { get; set; }
        public Task<HomeMember?> FindLinkedAsync(Guid familyId, Guid userId, CancellationToken cancellationToken) =>
            Revoked ? Task.FromResult<HomeMember?>(null) : members.FindLinkedAsync(familyId, userId, cancellationToken);
    }

    private sealed class AreaAdapter(RevocableMembers members) : IHomeAreaPreviewAdapter
    {
        public bool RevokeDuringRead { get; set; }
        public bool IncludeOtherMappings { get; set; }
        public string NewArea { get; set; } = "Study";
        public int Requests { get; private set; }
        public IReadOnlySet<string>? Candidates { get; private set; }
        public Task<IReadOnlyDictionary<string, string>> ListAreaAssignmentsAsync(Guid connectionId, IReadOnlySet<string> candidateIds,
            CancellationToken cancellationToken)
        {
            Requests++;
            Candidates = candidateIds;
            if (RevokeDuringRead)
                members.Revoked = true;
            var result = new Dictionary<string, string> { ["sensor.new"] = NewArea, ["sensor.restricted"] = "Do not show" };
            if (IncludeOtherMappings)
            {
                result["sensor.manual"] = "Another room";
                result["sensor.absent"] = "Absent room";
                result["camera.front"] = "Front";
            }
            return Task.FromResult<IReadOnlyDictionary<string, string>>(result);
        }
    }
}
