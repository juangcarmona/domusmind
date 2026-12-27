using DomusMind.Modules.Family;
using DomusMind.Modules.HouseholdAssets;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Responsibilities;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using DomusMind.Api.Controllers;
using DomusMind.Api.OpenApi;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.DependencyInjection;
using DomusMind.Contracts.HouseholdAssets;
using DomusMind.Domain.HouseholdAssets;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.HouseholdAssets.Persistence;
using DomusMind.Tests.HouseholdAssets;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.HouseholdAssets;

public sealed partial class HouseholdAssetsApiTests(AssetPostgreSqlFixture fixture) : IClassFixture<AssetPostgreSqlFixture>
{
    private string Assets => $"/api/families/{fixture.FamilyId.Value}/assets";
    private string Locations => $"/api/families/{fixture.FamilyId.Value}/asset-locations";

    [AssetPostgreSqlFact]
    public async Task HouseholdStorageKeepsItsHomePlacementAndWineDetails()
    {
        var home = Guid.NewGuid();
        using var server = await CreateHost(new AssignedTestHome(fixture.FamilyId.Value, home));
        using var client = AuthorizedClient(server);
        var rejected = await client.PostAsJsonAsync(Locations, new CreateAssetLocationRequest("Outside", HomeId: Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        var created = await client.PostAsJsonAsync(Locations, new CreateAssetLocationRequest("Storage room", HomeId: home));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var location = (await created.Content.ReadFromJsonAsync<AssetLocationResponse>())!;
        Assert.Equal(home, location.HomeId);
        Assert.Contains(location, (await client.GetFromJsonAsync<AssetLocationResponse[]>(Locations))!);

        var recorded = new AssetStorageDetails("Shelf B, blue box", 12, 2019);
        var details = new AssetDetailsRequest("Reserve", "Wine", Make: "Sample winery", LocationId: location.Id, Storage: recorded);
        var asset = await Register(client, details);
        Assert.Equal(recorded, asset.Storage);
        var legacy = await client.PutAsJsonAsync($"{Assets}/{asset.Id}", details with { Storage = null });
        Assert.Equal(HttpStatusCode.OK, legacy.StatusCode);
        var preserved = (await legacy.Content.ReadFromJsonAsync<AssetResponse>())!;
        Assert.Equal(recorded, preserved.Storage);

        var other = await CreateLocation(client, "Pantry");
        var moved = await client.PutAsJsonAsync($"{Assets}/{asset.Id}", details with
        {
            ExpectedRevision = preserved.Revision,
            LocationId = other.Id,
            Storage = recorded with { Placement = "Bottom shelf", Quantity = 0 },
        });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        var current = (await client.GetFromJsonAsync<AssetResponse>($"{Assets}/{asset.Id}"))!;
        Assert.Equal(other.Id, current.LocationId);
        Assert.Equal(new AssetStorageDetails("Bottom shelf", 0, 2019), current.Storage);
    }

    [AssetPostgreSqlFact]
    public async Task LifecycleUsesRealAuthorizationAndPreservesIdentityDetailsReferencesAndHistory()
    {
        using var server = await CreateHost();
        using var client = AuthorizedClient(server);
        var categories = await client.GetFromJsonAsync<string[]>($"{Assets}/categories");
        Assert.Contains("Other", categories!);
        var location = await CreateLocation(client, "Home");
        Assert.Null(location.Address);
        var parent = await Register(client, new("Property", "Property", LocationId: location.Id));
        var details = new AssetDetailsRequest("Boiler", "Appliance", "Acme", "One", "123", "Managed",
            parent.Id, location.Id, fixture.MemberId.Value, fixture.AreaId.Value);
        var asset = await Register(client, details);
        Assert.Equal("Active", asset.Status);
        Assert.NotEqual(fixture.UserId, asset.ResponsibleMemberId);
        Assert.NotEqual(location.Id, asset.Id);
        Dictionary<Guid, string> history;
        await using (var db = fixture.CreateContext())
            history = await db.EventLog.Where(x => x.AggregateId == asset.Id.ToString("D"))
                .ToDictionaryAsync(x => x.EventId, x => x.PayloadJson);
        Assert.NotEmpty(history);

        var removed = await client.DeleteAsync($"{Assets}/{asset.Id}");
        Assert.Equal(HttpStatusCode.OK, removed.StatusCode);
        var archived = await removed.Content.ReadFromJsonAsync<AssetResponse>();
        Assert.Equal(asset with { Status = "Archived", Revision = asset.Revision + 1 }, archived);
        Assert.Equal(archived, await client.GetFromJsonAsync<AssetResponse>($"{Assets}/{asset.Id}"));
        var archivedList = await client.GetFromJsonAsync<AssetResponse[]>($"{Assets}?archived=true");
        Assert.Contains(archivedList!, x => x.Id == asset.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"{Assets}/{asset.Id}", details with { Name = "Changed" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"{Assets}/{asset.Id}/archive", null)).StatusCode);
        Assert.Equal("Active", (await client.GetFromJsonAsync<AssetResponse>($"{Assets}/{parent.Id}"))!.Status);

        client.DefaultRequestHeaders.Remove("X-Test-User");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{Assets}/{asset.Id}")).StatusCode);
        client.DefaultRequestHeaders.Add("X-Test-User", Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"{Assets}/{asset.Id}/restore", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"{Assets}/{asset.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"{Assets}/{asset.Id}")).StatusCode);
        client.DefaultRequestHeaders.Remove("X-Test-User");
        client.DefaultRequestHeaders.Add("X-Test-User", fixture.UserId.ToString());
        var restored = await client.PostAsync($"{Assets}/{asset.Id}/restore", null);
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        Assert.Equal(asset with { Revision = asset.Revision + 2 }, await restored.Content.ReadFromJsonAsync<AssetResponse>());
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"{Assets}/{asset.Id}/restore", null)).StatusCode);
        await using (var db = fixture.CreateContext())
            foreach (var entry in history)
                Assert.Equal(entry.Value, (await db.EventLog.SingleAsync(x => x.EventId == entry.Key)).PayloadJson);
    }

    [AssetPostgreSqlFact]
    public async Task CrossHouseholdReferencesAndResourceLookupsAreRejectedWithoutMutation()
    {
        using var server = await CreateHost();
        using var client = AuthorizedClient(server);
        var foreignAsset = AssetId.New();
        var foreignLocation = AssetLocationId.New();
        await using (var db = fixture.CreateContext())
        {
            await using var assets = fixture.CreateModuleContext(db);
            assets.Set<Asset>().Add(Asset.Create(foreignAsset, fixture.ForeignFamilyId, "Private", "Other"));
            assets.Set<AssetLocation>().Add(AssetLocation.Create(foreignLocation, fixture.ForeignFamilyId, "Private location"));
            await assets.SaveChangesAsync();
        }
        var original = await Register(client, new("Tool", "Other"));
        var invalid = new[]
        {
            new AssetDetailsRequest("Changed", "Other", ParentAssetId: foreignAsset.Value),
            new AssetDetailsRequest("Changed", "Other", LocationId: foreignLocation.Value),
            new AssetDetailsRequest("Changed", "Other", ResponsibleMemberId: fixture.ForeignMemberId.Value),
            new AssetDetailsRequest("Changed", "Other", ResponsibleAreaId: fixture.ForeignAreaId.Value),
            new AssetDetailsRequest("Changed", "Other", ResponsibleMemberId: fixture.UserId),
            new AssetDetailsRequest("Changed", "Other", LocationId: Guid.NewGuid())
        };
        foreach (var details in invalid)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"{Assets}/{original.Id}", details)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Assets, details)).StatusCode);
            Assert.Equal(original, await client.GetFromJsonAsync<AssetResponse>($"{Assets}/{original.Id}"));
        }
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{Assets}/{foreignAsset.Value}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{Assets}/{foreignAsset.Value}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"{Assets}/{foreignAsset.Value}/restore", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/families/{fixture.ForeignFamilyId.Value}/assets/{foreignAsset.Value}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync($"/api/families/{fixture.ForeignFamilyId.Value}/assets", new AssetDetailsRequest("Other", "Other"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync($"/api/families/{fixture.ForeignFamilyId.Value}/asset-locations", new CreateAssetLocationRequest("Other"))).StatusCode);
    }

    [AssetPostgreSqlFact]
    public async Task SharedLocationDoesNotImplyContainmentAndCyclesAreRejected()
    {
        using var server = await CreateHost();
        using var client = AuthorizedClient(server);
        var location = await CreateLocation(client, "Workshop", "Example street");
        var a = await Register(client, new("A", "Equipment", LocationId: location.Id));
        var b = await Register(client, new("B", "Equipment", LocationId: location.Id));
        Assert.Null(a.ParentAssetId);
        Assert.Null(b.ParentAssetId);
        Assert.Null(a.ResponsibleAreaId);
        Assert.Null(b.ResponsibleMemberId);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"{Assets}/{b.Id}", new AssetDetailsRequest("B", "Equipment", ParentAssetId: a.Id, LocationId: location.Id))).StatusCode);
        var c = await Register(client, new("C", "Other", ParentAssetId: b.Id));
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"{Assets}/{a.Id}", new AssetDetailsRequest("Changed", "Other", ParentAssetId: c.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"{Assets}/{a.Id}", new AssetDetailsRequest("Changed", "Other", ParentAssetId: a.Id))).StatusCode);
        Assert.Equal(a, await client.GetFromJsonAsync<AssetResponse>($"{Assets}/{a.Id}"));
        Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync($"{Assets}/{a.Id}")).StatusCode);
        Assert.Equal("Active", (await client.GetFromJsonAsync<AssetResponse>($"{Assets}/{b.Id}"))!.Status);
        // Removing optional relationships is an explicit ordinary edit of an active asset.
        var detached = await client.PutAsJsonAsync($"{Assets}/{b.Id}", new AssetDetailsRequest("B", "Equipment", ManagementBasis: "Borrowed"));
        Assert.Equal(HttpStatusCode.OK, detached.StatusCode);
        var body = await detached.Content.ReadFromJsonAsync<AssetResponse>();
        Assert.Null(body!.ParentAssetId);
        Assert.Null(body.LocationId);
        Assert.Equal("Borrowed", body.ManagementBasis);
        var locations = await client.GetFromJsonAsync<AssetLocationResponse[]>(Locations);
        Assert.Contains(location, locations!);
    }

    [AssetPostgreSqlFact]
    public async Task TwoMembersCannotEditOrChangeLifecycleUsingTheSameStaleRevision()
    {
        var secondUser = Guid.NewGuid();
        var secondMember = MemberId.New();
        await using (var households = fixture.CreateFamilyContext())
        {
            var family = await households.Families.Include(x => x.Members).SingleAsync(x => x.Id == fixture.FamilyId);
            family.AddMember(secondMember, MemberName.Create("Second asset editor"), MemberRole.Adult, false, null,
                DateTime.UtcNow, secondUser);
            await households.SaveChangesAsync();
        }
        await using (var db = fixture.CreateContext())
        {
            db.AuthUsers.Add(new AuthUser { UserId = secondUser, MemberId = secondMember.Value,
                Email = $"{secondUser:N}@example.invalid", PasswordHash = "Test-only", CreatedAtUtc = DateTime.UtcNow });
            db.UserFamilyAccesses.Add(new UserFamilyAccess { UserId = secondUser, FamilyId = fixture.FamilyId.Value,
                GrantedAtUtc = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }

        using var server = await CreateHost();
        using var first = AuthorizedClient(server);
        using var second = AuthorizedClient(server, secondUser);
        using var outsider = AuthorizedClient(server, Guid.NewGuid());
        var details = new AssetDetailsRequest("Family car", "Vehicle", "Acme", "One", "Original", "Managed");
        var asset = await Register(first, details);
        var endpoint = $"{Assets}/{asset.Id}";
        var form = await second.GetFromJsonAsync<AssetResponse>(endpoint);
        Assert.Equal(asset, form);

        var writes = await Task.WhenAll(
            first.PutAsJsonAsync(endpoint, details with { Name = "First edit", ExpectedRevision = asset.Revision }),
            second.PutAsJsonAsync(endpoint, details with { SerialNumber = "Second edit", ExpectedRevision = form!.Revision }));
        using var accepted = Assert.Single(writes, response => response.StatusCode == HttpStatusCode.OK);
        using var rejected = Assert.Single(writes, response => response.StatusCode == HttpStatusCode.Conflict);
        var current = (await accepted.Content.ReadFromJsonAsync<AssetResponse>())!;
        Assert.Equal(asset.Revision + 1, current.Revision);
        Assert.Equal(current, await second.GetFromJsonAsync<AssetResponse>(endpoint));

        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.PutAsJsonAsync(endpoint, details with
        {
            ExpectedRevision = asset.Revision,
        })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await second.PostAsync($"{endpoint}/archive?expectedRevision={asset.Revision}", null)).StatusCode);

        var archives = await Task.WhenAll(
            first.PostAsync($"{endpoint}/archive?expectedRevision={current.Revision}", null),
            second.PostAsync($"{endpoint}/archive?expectedRevision={current.Revision}", null));
        using var archivedResponse = Assert.Single(archives, response => response.StatusCode == HttpStatusCode.OK);
        using var staleArchive = Assert.Single(archives, response => response.StatusCode == HttpStatusCode.Conflict);
        var archived = (await archivedResponse.Content.ReadFromJsonAsync<AssetResponse>())!;
        Assert.Equal(current with { Status = "Archived", Revision = current.Revision + 1 }, archived);
        Assert.Equal(HttpStatusCode.Conflict, (await first.PutAsJsonAsync(endpoint,
            details with { ExpectedRevision = archived.Revision })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await second.PostAsync($"{endpoint}/restore?expectedRevision={current.Revision}", null)).StatusCode);
        var restored = await second.PostAsync($"{endpoint}/restore?expectedRevision={archived.Revision}", null);
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        Assert.Equal(current with { Status = "Active", Revision = archived.Revision + 1 },
            await restored.Content.ReadFromJsonAsync<AssetResponse>());
    }

    [AssetPostgreSqlFact]
    public async Task RequiredDetailsAndCategoryShortlistAreValidated()
    {
        using var server = await CreateHost();
        using var client = AuthorizedClient(server);
        foreach (var invalid in new[] { new AssetDetailsRequest(" ", "Other"), new AssetDetailsRequest("Tool", "Unknown") })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Assets, invalid)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Locations, new CreateAssetLocationRequest(" "))).StatusCode);
        var asset = await Register(client, new("Simple asset without records", "Other"));
        Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync($"{Assets}/{asset.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"{Assets}/{asset.Id}/restore", null)).StatusCode);
    }

    private HttpClient AuthorizedClient(IHost server, Guid? user = null)
    {
        var client = server.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Test-User", (user ?? fixture.UserId).ToString());
        return client;
    }

    private async Task<AssetResponse> Register(HttpClient client, AssetDetailsRequest details)
    {
        var response = await client.PostAsJsonAsync(Assets, details);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        return (await response.Content.ReadFromJsonAsync<AssetResponse>())!;
    }

    private async Task<AssetLocationResponse> CreateLocation(HttpClient client, string name, string? address = null)
    {
        var response = await client.PostAsJsonAsync(Locations, new CreateAssetLocationRequest(name, address));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AssetLocationResponse>())!;
    }

    private Task<IHost> CreateHost(IAssignedHomeReader? homes = null) => new HostBuilder().ConfigureWebHost(builder => builder.UseTestServer().ConfigureServices(services =>
    {
        services.AddLogging();
        services.AddHttpContextAccessor();
        services.AddSingleton(fixture.Options);
        services.AddScoped<DomusMindDbContext>();
        services.AddDbContext<HouseholdAssetsDbContext>((sp, options) =>
            options.UseNpgsql(sp.GetRequiredService<DomusMindDbContext>().Database.GetDbConnection()));
        services.AddScoped<IDomusMindDbContext>(sp => sp.GetRequiredService<DomusMindDbContext>());
        services.AddApplication();
        services.AddHouseholdAssetsModule();
        if (homes is not null) services.AddSingleton(homes);
        services.AddResponsibilitiesHandlers();
        services.AddResponsibilitiesPersistence(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = fixture.ConnectionString }).Build());
        services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        services.AddScoped<IQueryDispatcher, QueryDispatcher>();
        services.AddScoped<IEventLogWriter, EventLogWriter>();
        services.AddScoped<IAssetMutationLock, AssetMutationLock>();
        services.AddScoped<IAssetReferenceReader, AssetReferenceReader>();
        services.AddFamilyModule();
        services.AddFamilyPersistence(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = fixture.ConnectionString }).Build());
        services.AddScoped<IFamilyAuthorizationService, FamilyAuthorizationService>();
        services.AddScoped<ICurrentUser, CurrentUserAccessor>();
        services.AddAuthentication("AssetTest").AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("AssetTest", _ => { });
        services.AddAuthorization();
        services.AddDomusMindOpenApi();
        services.AddControllers().AddApplicationPart(typeof(DomusMind.Api.Controllers.SystemController).Assembly);
    }).Configure(app =>
    {
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(endpoints => { endpoints.MapControllers(); endpoints.MapHouseholdAssetsEndpoints(); });
    })).StartAsync();

    private sealed class AssignedTestHome(Guid family, Guid home) : IAssignedHomeReader
    {
        public Task<bool> IsAssignedAsync(Guid familyId, Guid homeId, CancellationToken cancellationToken) =>
            Task.FromResult(familyId == family && homeId == home);
    }

    private sealed class TestAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Guid.TryParse(Request.Headers["X-Test-User"], out var user))
                return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.ToString())], Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
