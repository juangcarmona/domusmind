using System.Net;
using System.Net.Http.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Controllers;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Lists;
using DomusMind.Modules.Lists.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

public sealed class SquirrelShoppingEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string Path = "/api/agent/shopping/read";

    [Fact]
    public async Task Squirrel_reads_only_pending_shared_shopping_of_the_live_requesters_household()
    {
        await using var host = await StartAsync();
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var lists = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
            var shared = Shopping(AgentApiHost.Household, "Weekly shop", "Milk");
            var checkedItem = shared.AddItem(ListItemId.New(), ListItemName.Create("Checked product"), null, null, DateTime.UtcNow);
            shared.ToggleItem(checkedItem.Id, null, DateTime.UtcNow);
            var privateList = Shopping(AgentApiHost.Household, "Private shopping", "Hidden product");
            var archived = Shopping(AgentApiHost.Household, "Archived shopping", "Old product");
            archived.Archive(DateTime.UtcNow);
            lists.AddRange(shared, privateList, archived,
                Shopping(AgentApiHost.OtherHousehold, "Other household", "Other product"),
                Shopping(AgentApiHost.Household, "Travel planning", "Passport", "general"));
            lists.Entry(privateList).Property(list => list.Visibility).CurrentValue = ListVisibility.Private;
            await lists.SaveChangesAsync();
        }

        var squirrel = await ClaimAsync(host, "squirrel");
        squirrel.Item.Agent.Should().Be("squirrel");
        squirrel.AllowedTools.Should().Equal(ToolNames.ReadShopping);
        var response = await ReadAsync(host, squirrel);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        var result = (await response.Content.ReadFromJsonAsync<ShoppingReadToolResponse>())!;
        result.Lists.Should().Equal("Weekly shop");
        result.Pending.Should().Equal(new ShoppingPendingToolItem("Weekly shop", "Milk", "2"));
        result.Truncated.Should().BeFalse();
    }

    [Fact]
    public async Task Only_a_current_squirrel_claim_can_read_and_cannot_supply_a_household()
    {
        await using var host = await StartAsync();
        (await host.Client.GetAsync(Path)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Carol,
            new { text = "Read shopping", agent = "squirrel" }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var owl = await ClaimAsync(host, "owl");
        (await ReadAsync(host, owl)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var squirrel = await ClaimAsync(host, "squirrel");
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Get,
            $"{Path}?familyId={AgentApiHost.OtherHousehold}", squirrel.WorkToken))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"/api/agent-requests/{squirrel.Item.Id}/cancel", AgentApiHost.Alice)))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ReadAsync(host, squirrel)).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private Task<AgentApiHost> StartAsync() => AgentApiHost.StartAsync(database,
        configureServices: services =>
        {
            services.AddControllers().AddApplicationPart(typeof(AgentShoppingController).Assembly);
            using var configuration = new ConfigurationManager();
            configuration["ConnectionStrings:domusmind"] = database.ConnectionString;
            services.AddListsPersistence(configuration);
            services.AddListsHandlers();
        },
        configureApp: async app =>
        {
            app.MapControllers();
            await using var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options);
            await core.Database.MigrateAsync();
            await ListsModule.MigrateListsAsync(app.Services, CancellationToken.None);
        });

    private static SharedList Shopping(Guid family, string listName, string product, string kind = "shopping")
    {
        var list = SharedList.Create(ListId.New(), FamilyId.From(family), ListName.Create(listName),
            ListKind.Create(kind), null, null, null, DateTime.UtcNow);
        list.AddItem(ListItemId.New(), ListItemName.Create(product), "2", "Internal note", DateTime.UtcNow);
        return list;
    }

    private static async Task<ClaimWorkResponse> ClaimAsync(AgentApiHost host, string agent)
    {
        var request = host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Alice, new { text = "Read shopping", agent });
        (await host.Client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        return (await host.ClaimAsync())!;
    }

    private static Task<HttpResponseMessage> ReadAsync(AgentApiHost host, ClaimWorkResponse claim) =>
        host.Client.SendAsync(host.WithBearer(HttpMethod.Get, Path, claim.WorkToken));
}
