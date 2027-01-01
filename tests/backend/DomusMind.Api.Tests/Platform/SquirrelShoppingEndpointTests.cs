using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DomusMind.Modules.Responsibilities;
using DomusMind.Modules.Platform.Requests;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Responsibilities;
using DomusMind.Modules.Family.Contracts;
using System.Net;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using System.Net.Http.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Controllers;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Lists;
using DomusMind.Modules.Family;
using DomusMind.Modules.Lists.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

public sealed class SquirrelShoppingEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string Path = "/api/agent/shopping/read";

    [Fact]
    public async Task A_private_request_adds_once_and_only_its_author_can_undo_the_batch()
    {
        await using var host = await StartAsync();
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var lists = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
            lists.Add(Shopping(AgentApiHost.Household, "Weekly shop", "Tea"));
            await lists.SaveChangesAsync();
        }
        var claim = await ClaimAsync(host, "squirrel", "Add 2 litres of milk and bread to Weekly shop");
        var path = $"/api/agent/work/{claim.Item.Id}/complete";
        var body = new
        {
            answer = "Proposed",
            shopping = new { list = "Weekly shop", items = new object[] { new { name = "milk", quantity = "2 litres" }, new { name = "bread" } } }
        };
        for (var attempt = 0; attempt < 2; attempt++)
            (await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, path, claim.WorkToken, body))).StatusCode.Should().Be(HttpStatusCode.OK);

        var request = $"/api/agent-requests/{claim.Item.Id}";
        var answer = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, request, AgentApiHost.Alice));
        var result = await answer.Content.ReadFromJsonAsync<JsonElement>();
        result.GetProperty("answer").GetString().Should().Contain("milk").And.Contain("2 litres").And.Contain("bread");
        result.GetProperty("shopping").GetProperty("canUndo").GetBoolean().Should().BeTrue();
        await CheckItems("Tea", "milk", "bread");

        async Task<HttpStatusCode> Undo(Guid member) =>
            (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, request + "/shopping/undo", member))).StatusCode;

        (await Undo(AgentApiHost.Brian)).Should().Be(HttpStatusCode.NotFound);
        await CheckItems("Tea", "milk", "bread");
        (await Undo(AgentApiHost.Alice)).Should().Be(HttpStatusCode.OK);
        (await Undo(AgentApiHost.Alice)).Should().Be(HttpStatusCode.OK);
        await CheckItems("Tea");

        async Task CheckItems(params string[] expected)
        {
            await using var scope = host.Services.CreateAsyncScope();
            var lists = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
            var list = await lists.Set<SharedList>().Include(row => row.Items).SingleAsync();
            list.Items.Select(item => item.Name.Value).Should().BeEquivalentTo(expected);
        }
    }

    [Fact]
    public async Task A_changed_product_prevents_undo_of_the_entire_request()
    {
        await using var host = await StartAsync();
        await using var scope = host.Services.CreateAsyncScope();
        var lists = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
        var list = Shopping(AgentApiHost.Household, "Weekly shop", "Tea");
        lists.Add(list);
        await lists.SaveChangesAsync();

        var claim = await ClaimAsync(host, "owl", "Add milk and bread");
        var shopping = new { items = new[] { new { name = "milk" }, new { name = "bread" } } };
        var body = new { answer = "Proposed", shopping };
        var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken, body));
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        lists.ChangeTracker.Clear();
        var updated = await lists.Set<SharedList>().Include(row => row.Items).SingleAsync();
        var bread = updated.Items.Single(item => item.Name.Value == "bread");
        updated.ToggleItem(bread.Id, null, DateTime.UtcNow);
        await lists.SaveChangesAsync();
        var undo = await host.Client.SendAsync(host.AsMember(HttpMethod.Post,
            $"/api/agent-requests/{claim.Item.Id}/shopping/undo", AgentApiHost.Alice));
        var result = (await undo.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("shopping");
        result.GetProperty("status").GetString().Should().Be("changed");
        result.GetProperty("detail").GetString().Should().Contain("bread");
        result.GetProperty("canUndo").GetBoolean().Should().BeFalse();
        lists.ChangeTracker.Clear();
        var after = await lists.Set<SharedList>().Include(row => row.Items).SingleAsync();
        after.Items.Select(item => item.Name.Value).Should().BeEquivalentTo("Tea", "milk", "bread");
        after.Items.Single(item => item.Name.Value == "bread").Checked.Should().BeTrue();
    }

    [Fact]
    public async Task The_current_list_is_private_to_the_thread_and_earlier_details_need_confirmation()
    {
        await using var host = await StartAsync();
        await using var scope = host.Services.CreateAsyncScope();
        var lists = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
        lists.AddRange(Shopping(AgentApiHost.Household, "Weekly shop", "Tea"),
            Shopping(AgentApiHost.Household, "Picnic", "Apples"));
        await lists.SaveChangesAsync();

        async Task<(Guid Thread, Guid Request, string Status)> Add(string text, string name, string? list = null, Guid? conversationId = null)
        {
            var sent = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests",
                AgentApiHost.Alice, new { text, conversationId }));
            var thread = (await sent.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("conversationId").GetGuid();
            var claim = (await host.ClaimAsync())!;
            var proposed = new { answer = "Proposed", shopping = new { list, items = new[] { new { name } } } };
            var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
                $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken, proposed));
            complete.StatusCode.Should().Be(HttpStatusCode.OK);
            var reopened = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-conversations/{thread}", AgentApiHost.Alice));
            var turns = (await reopened.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("turns");
            var status = turns.EnumerateArray().Last().GetProperty("request").GetProperty("shopping").GetProperty("status").GetString();
            return (thread, claim.Item.Id, status!);
        }

        var first = await Add("Add milk to Picnic", "milk", "Picnic");
        first.Status.Should().Be("added");
        (await Add("Add bread", "bread")).Status.Should().Be("ambiguous");
        (await Add("Add rice", "rice", conversationId: first.Thread)).Status.Should().Be("added");
        var review = await Add("Add that again", "rice", conversationId: first.Thread);
        review.Status.Should().Be("confirm");
        lists.ChangeTracker.Clear();
        var picnic = await lists.Set<SharedList>().Include(row => row.Items).SingleAsync(row => row.Name == ListName.Create("Picnic"));
        picnic.Items.Select(item => item.Name.Value).Should().BeEquivalentTo("Apples", "milk", "rice");
        var path = $"/api/agent-requests/{review.Request}/shopping/confirm";
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path, AgentApiHost.Brian))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path, AgentApiHost.Alice))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path, AgentApiHost.Alice))).StatusCode.Should().Be(HttpStatusCode.OK);
        lists.ChangeTracker.Clear();
        var confirmed = await lists.Set<SharedList>().Include(row => row.Items).SingleAsync(row => row.Id == picnic.Id);
        confirmed.Items.Select(item => item.Name.Value).Should().BeEquivalentTo("Apples", "milk", "rice", "rice");
    }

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
        squirrel.AllowedTools.Should().BeEquivalentTo(ToolNames.ReadShopping, ToolNames.AddShopping, ToolNames.RecallRememberedFacts);
        var response = await ReadAsync(host, squirrel);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        var result = (await response.Content.ReadFromJsonAsync<ShoppingReadToolResponse>())!;
        result.Lists.Should().Equal("Weekly shop");
        result.Pending.Should().Equal(new ShoppingPendingToolItem("Weekly shop", "Milk", "2"));
        result.Truncated.Should().BeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Deleting_a_list_preserves_only_an_already_read_answer(bool readFirst)
    {
        await using var host = await StartAsync();
        await using var scope = host.Services.CreateAsyncScope();
        var lists = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
        var removed = Shopping(AgentApiHost.Household, "Picnic", "Apricots");
        lists.AddRange(removed, Shopping(AgentApiHost.Household, "Breakfast", "Toast"));
        await lists.SaveChangesAsync();

        var sent = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests",
            AgentApiHost.Alice, new { text = "Read shopping", agent = "squirrel" }));
        var thread = (await sent.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("conversationId").GetGuid();
        var claim = (await host.ClaimAsync())!;
        var tool = await ReadAsync(host, claim);
        (await tool.Content.ReadAsStringAsync()).Should().Contain("Apricots").And.Contain("Toast");
        const string answer = "Picnic: Apricots. Breakfast: Toast.";
        var completed = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken, new { answer }));
        completed.StatusCode.Should().Be(HttpStatusCode.OK);
        if (readFirst)
        {
            var first = await host.Client.SendAsync(host.AsMember(HttpMethod.Get,
                $"/api/agent-requests/{claim.Item.Id}", AgentApiHost.Alice));
            (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("answer").GetString().Should().Be(answer);
        }

        var commands = scope.ServiceProvider.GetRequiredService<DomusMind.Application.Abstractions.Messaging.ICommandDispatcher>();
        await commands.Dispatch(new DeleteList.Command(removed.Id.Value, AgentApiHost.Brian), default);
        var reopened = await host.Client.SendAsync(host.AsMember(HttpMethod.Get,
            $"/api/agent-conversations/{thread}", AgentApiHost.Alice));
        var request = (await reopened.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("turns")[0].GetProperty("request");
        if (readFirst)
            request.GetProperty("answer").GetString().Should().Be(answer);
        else
            request.GetProperty("outcomeCode").GetString().Should().Be("list_changed");
    }

    [Fact]
    public async Task An_upgrade_does_not_disclose_a_pending_answer_with_unknown_list_sources()
    {
        await using var host = await StartAsync();
        await using var scope = host.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var lists = services.GetRequiredService<ListsDbContext>();
        var creator = await services.GetRequiredService<IHouseholdReader>()
            .FindMemberByAccountAsync(AgentApiHost.Household, AgentApiHost.Brian, default);
        var list = Shopping(AgentApiHost.Household, "Picnic", "Apricots", creator: creator!.Id);
        lists.Add(list);
        await lists.SaveChangesAsync();

        var sent = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests",
            AgentApiHost.Alice, new { text = "Read shopping", agent = "squirrel" }));
        var thread = (await sent.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("conversationId").GetGuid();
        var claim = (await host.ClaimAsync())!;
        (await (await ReadAsync(host, claim)).Content.ReadAsStringAsync()).Should().Contain("Apricots");
        var completed = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken, new { answer = "Picnic: Apricots" }));
        completed.StatusCode.Should().Be(HttpStatusCode.OK);

        // Recreate the pre-upgrade schema with the completed outcome but no source tracking.
        var platform = services.GetRequiredService<PlatformDbContext>();
        var migrator = platform.GetService<IMigrator>();
        var migrations = platform.Database.GetMigrations().ToArray();
        migrations[^1].Should().EndWith("_TrackAgentListEvidence");
        await migrator.MigrateAsync(migrations[^2]);
        await migrator.MigrateAsync();

        var commands = services.GetRequiredService<DomusMind.Application.Abstractions.Messaging.ICommandDispatcher>();
        await commands.Dispatch(new UpdateList.Command(list.Id.Value, null, null, false, null, false, null, null,
            false, AgentApiHost.Brian, IsPrivate: true), default);
        var reopened = await host.Client.SendAsync(host.AsMember(HttpMethod.Get,
            $"/api/agent-conversations/{thread}", AgentApiHost.Alice));
        reopened.StatusCode.Should().Be(HttpStatusCode.OK);
        var request = (await reopened.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("turns")[0].GetProperty("request");
        request.GetRawText().Should().NotContain("Picnic").And.NotContain("Apricots");
        request.GetProperty("outcomeCode").GetString().Should().Be("list_changed");
    }

    [Fact]
    public async Task A_pending_answer_cannot_reveal_a_list_made_private_after_the_tool_read()
    {
        await using var host = await StartAsync();
        await using var scope = host.Services.CreateAsyncScope();
        var lists = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
        var creator = await scope.ServiceProvider.GetRequiredService<IHouseholdReader>()
            .FindMemberByAccountAsync(AgentApiHost.Household, AgentApiHost.Brian, default);
        var list = Shopping(AgentApiHost.Household, "Picnic", "Apricots", creator: creator!.Id);
        lists.Add(list);
        await lists.SaveChangesAsync();

        var claim = await ClaimAsync(host, "squirrel");
        (await (await ReadAsync(host, claim)).Content.ReadAsStringAsync()).Should().Contain("Apricots");
        var commands = scope.ServiceProvider.GetRequiredService<DomusMind.Application.Abstractions.Messaging.ICommandDispatcher>();
        await commands.Dispatch(new UpdateList.Command(list.Id.Value, null, null, false, null, false, null, null,
            false, AgentApiHost.Brian, IsPrivate: true), default);
        var complete = $"/api/agent/work/{claim.Item.Id}/complete";
        var completed = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, complete, claim.WorkToken, new { answer = "Picnic: Apricots" }));
        completed.StatusCode.Should().Be(HttpStatusCode.OK);
        var answer = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-requests/{claim.Item.Id}", AgentApiHost.Alice));
        answer.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await answer.Content.ReadFromJsonAsync<JsonElement>();
        result.GetProperty("outcomeCode").GetString().Should().Be("list_changed");
        result.GetRawText().Should().NotContain("Picnic").And.NotContain("Apricots");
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

    [Fact]
    public async Task A_child_can_add_to_a_shared_list_and_undo_their_own_addition_in_Chat()
    {
        await using var host = await StartAsync(child: true);
        await using var scope = host.Services.CreateAsyncScope();
        var lists = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
        lists.Add(Shopping(AgentApiHost.Household, "Picnic", "Bread"));
        await lists.SaveChangesAsync();

        var request = host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Carol,
            new { text = "Add pears to Picnic", childDisclosureRevision = ChildChatDisclosure.For("en").Revision });
        (await host.Client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        var claim = (await host.ClaimAsync())!;
        claim.AllowedTools.Should().Contain(ToolNames.AddShopping).And.NotContain(ToolNames.ReadAgenda);
        var body = new { answer = "Proposed", shopping = new { list = "Picnic", items = new[] { new { name = "pears" } } } };
        var path = $"/api/agent/work/{claim.Item.Id}/complete";
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, path, claim.WorkToken, body))).StatusCode.Should().Be(HttpStatusCode.OK);

        var roster = scope.ServiceProvider.GetRequiredService<IHouseholdReader>();
        var child = await roster.FindMemberByAccountAsync(AgentApiHost.Household, AgentApiHost.Carol, default);
        var items = await lists.Set<SharedList>().AsNoTracking().Include(l => l.Items).SingleAsync();
        items.Items.Single(i => i.Name.Value == "pears").CreatedByMemberId.Should().Be(child!.Id);
        var undo = $"/api/agent-requests/{claim.Item.Id}/shopping/undo";
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, undo, AgentApiHost.Alice))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, undo, AgentApiHost.Carol))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await lists.Set<SharedList>().AsNoTracking().Include(l => l.Items).SingleAsync()).Items.Should().ContainSingle();
    }

    [Fact]
    public async Task A_plan_for_someone_else_requires_an_available_group()
    {
        await using var host = await StartAsync(plans: true);
        var path = await OfferAsync(host, AgentApiHost.Alice, "Brian");
        var preview = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        var view = (await preview.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("plan");
        view.GetProperty("groupUnavailable").GetBoolean().Should().BeTrue();
        view.GetProperty("canConfirm").GetBoolean().Should().BeFalse();
        await using var scope = host.Services.CreateAsyncScope();
        await AddGroupAsync(scope.ServiceProvider.GetRequiredService<DomusMindDbContext>());
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path + "/plan/confirm", AgentApiHost.Alice))).EnsureSuccessStatusCode();
        (await scope.ServiceProvider.GetRequiredService<ICalendarPlanReader>().GetPlansAsync(AgentApiHost.Household, default)).Should().BeEmpty();
    }

    [Fact]
    public async Task A_plan_without_a_stated_date_cannot_be_confirmed()
    {
        await using var host = await StartAsync(plans: true);
        var path = await OfferAsync(host, AgentApiHost.Alice, "Alice", "Schedule Rehearsal for Alice at 20:00");
        var preview = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        (await preview.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("plan").GetProperty("canConfirm").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Only_the_requester_can_confirm_a_plan_and_late_presses_leave_the_agenda_alone()
    {
        await using var host = await StartAsync(plans: true);
        await using var scope = host.Services.CreateAsyncScope();
        var members = scope.ServiceProvider.GetRequiredService<IHouseholdReader>();
        var brian = await members.FindMemberByAccountAsync(AgentApiHost.Household, AgentApiHost.Brian, default);
        var writer = scope.ServiceProvider.GetRequiredService<ICalendarWriter>();
        await writer.SchedulePlanAsync("Practice", AgentApiHost.Household, "2030-05-04", "19:30", "2030-05-04",
            "21:00", null, null, [brian!.Id], null, AgentApiHost.Alice, default);
        await AddGroupAsync(scope.ServiceProvider.GetRequiredService<DomusMindDbContext>());
        var path = await OfferAsync(host, AgentApiHost.Alice, "Brian");
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path + "/plan/confirm", AgentApiHost.Brian)))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        var pending = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        var preview = await pending.Content.ReadFromJsonAsync<JsonElement>();
        preview.GetProperty("plan").GetProperty("canConfirm").GetBoolean().Should().BeTrue();
        preview.GetProperty("answer").GetString().Should().Contain("Brian").And.Contain("Rehearsal").And.Contain("Practice");
        host.Clock!.Advance(TimeSpan.FromMinutes(11));
        var expired = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path + "/plan/confirm", AgentApiHost.Alice));
        (await expired.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("plan").GetProperty("status").GetString().Should().Be("expired");
        var reader = scope.ServiceProvider.GetRequiredService<ICalendarPlanReader>();
        (await reader.GetPlansAsync(AgentApiHost.Household, default)).Single().Title.Should().Be("Practice");
    }

    [Fact]
    public async Task A_child_can_confirm_only_their_own_plan()
    {
        await using var host = await StartAsync(child: true, plans: true);
        var denied = await OfferAsync(host, AgentApiHost.Carol, "Brian");
        var answer = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, denied, AgentApiHost.Carol));
        (await answer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("plan").GetProperty("status").GetString().Should().Be("restricted");
        var own = await OfferAsync(host, AgentApiHost.Carol, "Carol");
        var result = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, own + "/plan/confirm", AgentApiHost.Carol));
        result.StatusCode.Should().Be(HttpStatusCode.OK);
        await using var scope = host.Services.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<ICalendarPlanReader>();
        var members = scope.ServiceProvider.GetRequiredService<IHouseholdReader>();
        var child = await members.FindMemberByAccountAsync(AgentApiHost.Household, AgentApiHost.Carol, default);
        (await reader.GetPlansAsync(AgentApiHost.Household, default)).Single().ParticipantIds.Should().Equal(child!.Id);
    }

    [Fact]
    public async Task A_household_plan_overlaps_every_members_offer()
    {
        await using var host = await StartAsync(plans: true);
        await using var scope = host.Services.CreateAsyncScope();
        var writer = scope.ServiceProvider.GetRequiredService<ICalendarWriter>();
        await writer.SchedulePlanAsync("Dinner", AgentApiHost.Household, "2030-05-04", "19:30", "2030-05-04",
            "21:00", null, null, [], null, AgentApiHost.Alice, default);
        var path = await OfferAsync(host, AgentApiHost.Alice, "Alice");
        var result = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        (await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("answer").GetString().Should().Contain("Dinner");
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path + "/plan/confirm", AgentApiHost.Alice))).EnsureSuccessStatusCode();
        var reader = scope.ServiceProvider.GetRequiredService<ICalendarPlanReader>();
        (await reader.GetPlansAsync(AgentApiHost.Household, default)).Select(plan => plan.Title)
            .Should().BeEquivalentTo(["Dinner", "Rehearsal"]);
    }

    [Fact]
    public async Task A_plan_shows_routines_and_busy_time_without_private_calendar_details()
    {
        await using var host = await StartAsync(plans: true);
        var path = await OfferAsync(host, AgentApiHost.Alice, "Alice");
        var result = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        var answer = (await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("answer").GetString();
        answer.Should().Contain("Training").And.Contain("Busy").And.NotContain("Confidential");
    }

    [Fact]
    public async Task A_declined_offer_stays_closed_after_reopening_and_cannot_create_a_plan()
    {
        await using var host = await StartAsync(plans: true);
        var path = await OfferAsync(host, AgentApiHost.Alice, "Alice");
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path + "/plan/cancel", AgentApiHost.Brian)))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path + "/plan/cancel", AgentApiHost.Alice)))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path + "/plan/confirm", AgentApiHost.Alice));
        (await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("plan").GetProperty("status").GetString().Should().Be("cancelled");
        await using var scope = host.Services.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<ICalendarPlanReader>().GetPlansAsync(AgentApiHost.Household, default)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("Schedule Rehearsal for Alice on May 4")]
    [InlineData("Programa Rehearsal para Alice el 4 de mayo a las 8")]
    [InlineData("Schedule Rehearsal for Alice at 19:00")]
    public async Task An_unstated_ambiguous_or_different_time_cannot_be_confirmed(string text)
    {
        await using var host = await StartAsync(plans: true);
        var path = await OfferAsync(host, AgentApiHost.Alice, "Alice", text);
        var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        var plan = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("plan");
        plan.GetProperty("canConfirm").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task A_withheld_plan_cannot_be_confirmed_from_an_old_tab()
    {
        await using var host = await StartAsync(plans: true);
        var path = await OfferAsync(host, AgentApiHost.Alice, "Alice");
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
        var id = Guid.Parse(path.Split('/').Last());
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE platform.work_items SET document_derived = true WHERE id = {id}");
        var hidden = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        var read = await hidden.Content.ReadFromJsonAsync<JsonElement>();
        read.GetProperty("outcomeCode").GetString().Should().Be("document_changed");
        var threads = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/agent-conversations", AgentApiHost.Alice));
        var thread = (await threads.Content.ReadFromJsonAsync<JsonElement>())[0].GetProperty("id").GetGuid();
        host.Clock!.Advance(TimeSpan.FromSeconds(1));
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Alice,
            new { text = "What else?", conversationId = thread }))).EnsureSuccessStatusCode();
        var followup = (await host.ClaimAsync())!;
        followup.Item.Input.Should().NotContain(id.ToString()).And.NotContain("Rehearsal ·");
        var result = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path + "/plan/confirm", AgentApiHost.Alice));
        var reader = scope.ServiceProvider.GetRequiredService<ICalendarPlanReader>();
        (await reader.GetPlansAsync(AgentApiHost.Household, default)).Should().BeEmpty();
        read.GetProperty("plan").ValueKind.Should().Be(JsonValueKind.Null);
        (await result.Content.ReadAsStringAsync()).Should().Contain("document_changed").And.NotContain("Rehearsal");
    }

    [Fact]
    public async Task A_correction_closes_the_replaced_offer_before_either_button_is_pressed()
    {
        await using var host = await StartAsync(plans: true);
        var conversation = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests",
            AgentApiHost.Alice, new { text = "Schedule a practice on 2030-05-04 at 19:00" }));
        var thread = (await conversation.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("conversationId").GetGuid();
        var claim = (await host.ClaimAsync())!;
        var complete = $"/api/agent/work/{claim.Item.Id}/complete";
        var proposal = new { answer = "Proposed", plan = new { title = "practice", date = "2030-05-04", time = "19:00" } };
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, complete, claim.WorkToken, proposal))).EnsureSuccessStatusCode();
        host.Clock!.Advance(TimeSpan.FromSeconds(1));
        var next = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests",
            AgentApiHost.Alice, new { text = "Better at 20:00", conversationId = thread }));
        next.EnsureSuccessStatusCode();
        var correction = (await host.ClaimAsync())!;
        correction.Item.Input.Should().Contain(claim.Item.Id.ToString());
        var replacement = new { answer = "Proposed", plan = new { title = "practice", date = "2030-05-04", time = "20:00", replacesPendingPlan = claim.Item.Id } };
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{correction.Item.Id}/complete",
            correction.WorkToken, replacement))).EnsureSuccessStatusCode();
        var updated = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-requests/{correction.Item.Id}", AgentApiHost.Alice));
        var corrected = (await updated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("plan");
        corrected.GetProperty("status").GetString().Should().Be("confirm");
        corrected.GetProperty("replacesPendingPlan").GetGuid().Should().Be(claim.Item.Id);
        foreach (var id in new[] { claim.Item.Id, correction.Item.Id })
            (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"/api/agent-requests/{id}/plan/confirm", AgentApiHost.Alice))).EnsureSuccessStatusCode();
        await using var scope = host.Services.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<ICalendarPlanReader>();
        (await reader.GetPlansAsync(AgentApiHost.Household, default)).Single().Time.Should().Be(new TimeOnly(20, 0));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_private_confirmation_queues_one_notice_only_for_the_offered_audience(bool changed)
    {
        await using var host = await StartAsync(plans: true);
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
        var group = await AddGroupAsync(db);
        var path = await OfferAsync(host, AgentApiHost.Alice, "Brian");
        var preview = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        (await preview.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("plan").GetProperty("notifyGroup").GetBoolean().Should().BeTrue();
        if (changed)
        {
            group.Generation++;
            group.ChatId = -63;
            await db.SaveChangesAsync();
            await db.Set<TelegramReadGrantRecord>().ExecuteUpdateAsync(set => set.SetProperty(row => row.PairingGeneration, group.Generation));
        }
        for (var attempt = 0; attempt < 2; attempt++)
            (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path + "/plan/confirm", AgentApiHost.Alice))).EnsureSuccessStatusCode();
        var reader = scope.ServiceProvider.GetRequiredService<ICalendarPlanReader>();
        var plans = await reader.GetPlansAsync(group.FamilyId, default);
        plans.Should().HaveCount(changed ? 0 : 1);
        var notices = await db.Database.SqlQueryRaw<Guid>("SELECT created_plan_id AS \"Value\" FROM telegram_shopping_proposals WHERE plan_notice_revision IS NOT NULL").ToListAsync();
        notices.Should().BeEquivalentTo(plans.Select(plan => plan.Id));
    }

    private sealed class PlanCalendars(IHouseholdReader members) : ICalendarExternalEntryReader
    {
        public async Task<IReadOnlyList<ExternalCalendarEntryRecord>> GetEntriesAsync(IReadOnlyCollection<Guid> ids,
            DateOnly start, DateOnly end, CancellationToken ct, Guid? privateOwner = null, bool includeGoogleCalendarEntries = true)
        {
            var owner = await members.FindMemberByAccountAsync(AgentApiHost.Household, AgentApiHost.Alice, ct);
            if (!ids.Contains(owner!.Id)) return [];
            var begin = new DateTime(2030, 5, 4, 17, 30, 0, DateTimeKind.Utc);
            return [new(Guid.NewGuid(), owner.Id, "Confidential", begin, begin.AddHours(1), false, "confirmed", null, null, null, null)];
        }

        public Task<IReadOnlyList<Guid>> GetMembersWithStoppedCalendarsAsync(IReadOnlyCollection<Guid> ids,
            CancellationToken ct, bool includeGoogleCalendarEntries = true, Guid? privateOwner = null) =>
            Task.FromResult<IReadOnlyList<Guid>>([]);
    }

    private static async Task<TelegramPairingRecord> AddGroupAsync(DomusMindDbContext db, string zone = "Europe/Madrid")
    {
        var group = new TelegramPairingRecord
        {
            Id = Guid.NewGuid(), FamilyId = AgentApiHost.Household, State = "Verified", BotId = 51, ChatId = -62,
            BotUsername = "fixture_bot", ChatTitle = "Example", ManagerUserId = AgentApiHost.Alice,
        };
        db.Add(group);
        db.Add(new TelegramReadGrantRecord
        {
            Id = Guid.NewGuid(), PairingId = group.Id, FamilyId = group.FamilyId, PairingGeneration = group.Generation,
            AuthorizerUserId = AgentApiHost.Alice, CapabilitiesJson = """["Agenda"]""", ReadTimeZone = zone,
        });
        await db.SaveChangesAsync();
        return group;
    }

    [Fact]
    public async Task A_stale_group_timezone_cannot_authorize_a_plan()
    {
        await using var host = await StartAsync(plans: true);
        await using var scope = host.Services.CreateAsyncScope();
        await AddGroupAsync(scope.ServiceProvider.GetRequiredService<DomusMindDbContext>(), "Europe/Berlin");
        var path = await OfferAsync(host, AgentApiHost.Alice, "Brian");
        var preview = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        (await preview.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("plan").GetProperty("canConfirm").GetBoolean().Should().BeFalse();
    }

    private static async Task<string> OfferAsync(AgentApiHost host, Guid user, string participant, string? question = null)
    {
        var request = host.AsMember(HttpMethod.Post, "/api/agent-requests", user, new
        {
            text = question ?? $"Schedule Rehearsal for {participant} on 2030-05-04 at 20:00",
            childDisclosureRevision = user == AgentApiHost.Carol ? ChildChatDisclosure.For("en").Revision : null,
        });
        (await host.Client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        var claim = (await host.ClaimAsync())!;
        claim.AllowedTools.Should().Contain(TelegramToolNames.OfferPlan);
        var body = new
        {
            answer = "Proposed",
            plan = new { title = "Rehearsal", date = "2030-05-04", time = "20:00", participants = new[] { participant } }
        };
        for (var attempt = 0; attempt < 2; attempt++)
            (await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
                $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken, body))).StatusCode.Should().Be(HttpStatusCode.OK);
        return $"/api/agent-requests/{claim.Item.Id}";
    }

    private Task<AgentApiHost> StartAsync(bool child = false, bool plans = false) => AgentApiHost.StartAsync(database,
        fakeClock: plans,
        settings: new Dictionary<string, string?> { ["Tests:ChildInHousehold"] = child.ToString(),
            ["Tests:HouseholdTimeZone"] = "Europe/Madrid", ["Tests:PlanConflicts"] = plans.ToString() },
        configureServices: services =>
        {
            services.AddControllers().AddApplicationPart(typeof(AgentShoppingController).Assembly);
            services.AddFamilyPersistence(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = database.ConnectionString })
                .Build());
            services.AddResponsibilitiesHandlers();
            services.AddResponsibilitiesPersistence(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = database.ConnectionString })
                .Build());
            services.AddListsHandlers().AddListsRealtime();
            if (plans)
            {
                var configuration = new ConfigurationBuilder()
                    .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = database.ConnectionString })
                    .Build();
                services.AddResponsibilitiesPersistence(configuration);
                services.AddResponsibilitiesHandlers();
                services.AddCalendarHandlers(configuration);
                services.AddScoped<ICalendarExternalEntryReader, PlanCalendars>();
                var telegram = new ServiceCollection();
                telegram.AddTelegramInfrastructure(configuration);
                ((ICollection<ServiceDescriptor>)services).Add(telegram.Single(entry => entry.ServiceType == typeof(DomusMind.Application.Abstractions.Integrations.Telegram.IChatPlanNotices)));
            }
            services.AddDbContext<DomusMindDbContext>(options => options.UseNpgsql(database.ConnectionString));
            services.AddScoped<DomusMind.Application.Abstractions.Persistence.IEventLogWriter, DomusMind.Infrastructure.Events.EventLogWriter>();
            services.AddScoped<DomusMind.Modules.Lists.Contracts.IShoppingWriteSession, ShoppingWriteSession>();
            services.AddScoped<DomusMind.Application.Abstractions.Security.IFamilyAuthorizationService, HouseholdAccess>();
        },
        configureApp: async app =>
        {
            app.MapControllers();
            await using var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options);
            await core.Database.MigrateAsync();
            await FamilyModule.MigrateFamilyAsync(app.Services, CancellationToken.None);
            await ListsModule.MigrateListsAsync(app.Services, CancellationToken.None);
            await core.Database.ExecuteSqlRawAsync("TRUNCATE lists.shared_lists CASCADE");
            if (plans)
            {
                await CalendarModule.MigrateCalendarAsync(app.Services, CancellationToken.None);
                await core.Database.ExecuteSqlRawAsync("TRUNCATE telegram_pairings, telegram_read_grants, telegram_shopping_proposals CASCADE");
                await core.Database.ExecuteSqlRawAsync("TRUNCATE calendar.calendar_events CASCADE");
            }
        });

    private static SharedList Shopping(Guid family, string listName, string product, string kind = "shopping", Guid? creator = null)
    {
        var list = SharedList.Create(ListId.New(), FamilyId.From(family), ListName.Create(listName),
            ListKind.Create(kind), null, null, null, DateTime.UtcNow, creator);
        list.AddItem(ListItemId.New(), ListItemName.Create(product), "2", "Internal note", DateTime.UtcNow);
        return list;
    }

    private static async Task<ClaimWorkResponse> ClaimAsync(AgentApiHost host, string agent, string text = "Read shopping")
    {
        var request = host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Alice, new { text, agent });
        (await host.Client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        return (await host.ClaimAsync())!;
    }

    private static Task<HttpResponseMessage> ReadAsync(AgentApiHost host, ClaimWorkResponse claim) =>
        host.Client.SendAsync(host.WithBearer(HttpMethod.Get, Path, claim.WorkToken));
}
