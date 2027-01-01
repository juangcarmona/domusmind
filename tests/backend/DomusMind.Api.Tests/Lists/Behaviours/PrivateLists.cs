using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Api.Tests.MealPlanning.Behaviours;
using FluentAssertions;
using static DomusMind.Api.Tests.Lists.Behaviours.ListsHousehold;

namespace DomusMind.Api.Tests.Lists.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class PrivateLists(ComposedApp app)
{
    [Fact]
    public async Task A_hidden_plan_list_is_indistinguishable_from_absence_and_does_not_mask_a_shared_list()
    {
        var lists = await CreateAsync(app);
        var other = lists.Home.Adult.Client;
        var plan = Guid.NewGuid();
        var lookup = $"/api/shared-lists/by-entity/CalendarEvent/{plan}";
        var empty = await other.GetAsync(lookup);
        empty.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var hidden = await lists.CreateListAsync("Surprise", plan);
        await SucceedsAsync(lists.Client.PatchAsJsonAsync($"/api/shared-lists/{hidden}", new { isPrivate = true }));
        var absent = await other.GetAsync(lookup);
        absent.StatusCode.Should().Be(empty.StatusCode);
        (await absent.Content.ReadAsStringAsync()).Should().Be(await empty.Content.ReadAsStringAsync());

        var created = await other.PostAsJsonAsync("/api/shared-lists",
            new CreateListRequest(lists.Home.Id, "Picnic", null, null, plan));
        var shared = (await created.Content.ReadFromJsonAsync<CreateListResponse>())!.ListId;
        var result = await other.GetFromJsonAsync<GetListByLinkedEntityResponse>(lookup);
        result!.ListId.Should().Be(shared);
        result.Name.Should().Be("Picnic");
        async Task CheckBothAsync(HttpClient client)
        {
            var response = await client.GetAsync(lookup);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var body = await response.Content.ReadAsStringAsync();
            body.Should().Contain("Surprise").And.Contain("Picnic");
        }

        await CheckBothAsync(lists.Client);
        await SucceedsAsync(lists.Client.PatchAsJsonAsync($"/api/shared-lists/{hidden}", new { isPrivate = false }));
        await CheckBothAsync(other);
    }

    [Fact]
    public async Task Private_at_creation_hides_direct_linked_and_collection_reads_and_blocks_writes()
    {
        var lists = await CreateAsync(app);
        var other = lists.Home.Adult.Client;
        var plan = Guid.NewGuid();
        var created = await lists.Client.PostAsJsonAsync("/api/shared-lists",
            new { familyId = lists.Home.Id, name = "Gifts", linkedPlanId = plan, isPrivate = true });
        var id = (await created.Content.ReadFromJsonAsync<CreateListResponse>())!.ListId;
        var item = await lists.AddAsync(id, "Kite");
        var path = $"/api/shared-lists/{id}";
        (await lists.OpenAsync(id)).IsPrivate.Should().BeTrue();
        var browse = $"/api/shared-lists/family/{lists.Home.Id}";
        await IsRefusedAsync(other.GetAsync(path), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.GetAsync($"{path}/events"), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.GetAsync($"/api/shared-lists/by-entity/CalendarEvent/{plan}"), HttpStatusCode.NotFound);
        (await other.GetStringAsync(browse)).Should().NotContain("Gifts");
        var hidden = await other.PatchAsJsonAsync(path, new { isPrivate = false });
        var missing = await other.PatchAsJsonAsync($"/api/shared-lists/{Guid.NewGuid()}", new { isPrivate = false });
        hidden.StatusCode.Should().Be(HttpStatusCode.NotFound);
        missing.StatusCode.Should().Be(hidden.StatusCode);
        (await hidden.Content.ReadAsStringAsync()).Should().Be(await missing.Content.ReadAsStringAsync());
        await IsRefusedAsync(other.PatchAsJsonAsync($"{path}/name", new { name = "Other" }), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.DeleteAsync($"{path}/link"), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.PatchAsJsonAsync($"{path}/link", new { linkedEntityType = "CalendarEvent", linkedEntityId = plan }), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.PatchAsJsonAsync($"{path}/items/{item}/context", new { targetMemberId = lists.Home.Adult.MemberId }), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.PostAsJsonAsync($"{path}/items", new { name = "Ball" }), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.PostAsync($"{path}/items/{item}/toggle", null), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.PatchAsJsonAsync($"{path}/items/{item}", new { name = "Ball" }), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.PatchAsJsonAsync($"{path}/items/{item}/importance", new { importance = true }), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.PatchAsJsonAsync($"{path}/items/{item}/temporal", new { dueDate = "2027-01-04" }), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.DeleteAsync($"{path}/items/{item}/temporal"), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.PatchAsJsonAsync($"{path}/items/order", new { itemIds = new[] { item } }), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.DeleteAsync($"{path}/items/{item}"), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.PostAsync($"{path}/archive", null), HttpStatusCode.NotFound);
        await IsRefusedAsync(other.DeleteAsync(path), HttpStatusCode.NotFound);
        (await lists.OpenAsync(id)).Items.Should().ContainSingle().Which.Checked.Should().BeFalse();
        await SucceedsAsync(lists.ArchiveAsync(id));
        (await other.GetStringAsync($"{browse}?archivedOnly=true")).Should().NotContain("Gifts");
        await IsRefusedAsync(other.PostAsync($"{path}/restore", null), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Only_creator_can_change_audience_and_dated_items_follow_it()
    {
        var lists = await CreateAsync(app);
        var other = lists.Home.Adult.Client;
        var id = await lists.CreateListAsync();
        var item = await lists.AddAsync(id, "Kite");
        var day = new DateOnly(2027, 1, 4);
        var path = $"/api/shared-lists/{id}";
        await SucceedsAsync(lists.Client.PatchAsJsonAsync($"{path}/items/{item}/temporal", new { dueDate = day }));
        await SucceedsAsync(other.GetAsync(path));
        await IsRefusedAsync(other.PatchAsJsonAsync(path, new { isPrivate = true }), HttpStatusCode.Forbidden);
        await SucceedsAsync(lists.Client.PatchAsJsonAsync(path, new { isPrivate = true }));
        await IsRefusedAsync(other.GetAsync(path), HttpStatusCode.NotFound);
        (await lists.AgendaDaysAsync(item, day)).Should().BeEmpty();
        (await lists.MemberAgendaDaysAsync(item, day, day)).Should().ContainSingle();
        var agenda = $"/api/families/{lists.Home.Id}/members/{lists.Home.Manager.MemberId}/agenda?from={day:yyyy-MM-dd}&to={day:yyyy-MM-dd}";
        (await other.GetStringAsync(agenda)).Should().NotContain("Kite");
        var grid = $"/api/families/{lists.Home.Id}/weekly-grid?weekStart={day:yyyy-MM-dd}";
        var personalGrid = $"{grid}&personalMemberId={lists.Home.Manager.MemberId}";
        (await lists.Client.GetStringAsync(grid)).Should().NotContain("Kite");
        (await lists.Client.GetStringAsync(personalGrid)).Should().Contain("Kite");
        (await other.GetStringAsync(personalGrid)).Should().NotContain("Kite");
        (await lists.Client.GetStringAsync($"/api/events?familyId={lists.Home.Id}")).Should().NotContain("Kite");
        (await other.GetStringAsync($"/api/events?familyId={lists.Home.Id}")).Should().NotContain("Kite");
        await SucceedsAsync(lists.Client.PatchAsJsonAsync(path, new { isPrivate = false }));
        (await other.GetStringAsync(path)).Should().Contain("Kite");
        (await lists.AgendaDaysAsync(item, day)).Should().ContainSingle();
    }

    [Fact]
    public async Task A_meal_plan_hides_the_private_shopping_link_and_its_version()
    {
        var meals = await MealsHousehold.CreateAsync(app);
        var recipe = await meals.RecipeAsync("Bread", null, new IngredientRequest("Flour", 500, "g"));
        var plan = (await meals.PlanAsync(new DateOnly(2027, 1, 4))).Id;
        await SucceedsAsync(meals.AssignRecipeAsync(plan, "Monday", "Breakfast", recipe));
        var response = await meals.RequestShoppingAsync(plan);
        var list = (await response.Content.ReadFromJsonAsync<RequestShoppingListResponse>())!.ShoppingListId;
        await SucceedsAsync(meals.Client.PatchAsJsonAsync($"/api/shared-lists/{list}", new { isPrivate = true }));
        var other = await meals.Home.Adult.Client.GetFromJsonAsync<GetMealPlanResponse>($"/api/meal-plans/{plan}");
        other!.MealPlan!.ShoppingListId.Should().BeNull();
        other.MealPlan.ShoppingListVersion.Should().Be(0);
        (await meals.OpenPlanAsync(plan)).ShoppingListId.Should().Be(list);
    }

    [Fact]
    public async Task Becoming_a_child_keeps_earlier_private_lists_closed_to_managers()
    {
        var lists = await CreateAsync(app);
        var member = lists.Home.Adult;
        async Task<Guid> CreatePrivateAsync(string name)
        {
            var created = await member.Client.PostAsJsonAsync("/api/shared-lists",
                new { familyId = lists.Home.Id, name, isPrivate = true });
            created.EnsureSuccessStatusCode();
            return (await created.Content.ReadFromJsonAsync<CreateListResponse>())!.ListId;
        }

        var earlier = await CreatePrivateAsync("Surprise");
        await SucceedsAsync(lists.Client.PutAsJsonAsync($"/api/families/{lists.Home.Id}/members/{member.MemberId}",
            new { name = "Mira", role = "Child", isManager = false }));
        var later = await CreatePrivateAsync("Picnic");
        await IsRefusedAsync(lists.Client.GetAsync($"/api/shared-lists/{earlier}"), HttpStatusCode.NotFound);
        await SucceedsAsync(lists.Client.GetAsync($"/api/shared-lists/{later}"));
        (await lists.ActiveListsAsync()).Should().ContainSingle().Which.Id.Should().Be(later);
        await SucceedsAsync(member.Client.GetAsync($"/api/shared-lists/{earlier}"));
    }

    [Fact]
    public async Task Manager_can_inspect_but_not_edit_a_child_list()
    {
        var lists = await CreateAsync(app);
        var child = lists.Home.Child.Client;
        var created = await child.PostAsJsonAsync("/api/shared-lists",
            new { familyId = lists.Home.Id, name = "Shells", isPrivate = true });
        var id = (await created.Content.ReadFromJsonAsync<CreateListResponse>())!.ListId;
        var path = $"/api/shared-lists/{id}";
        (await lists.ActiveListsAsync()).Should().ContainSingle(x => x.Id == id && x.IsPrivate);
        await SucceedsAsync(lists.Client.GetAsync(path));
        var added = await child.PostAsJsonAsync($"{path}/items", new { name = "Pebble" });
        var item = (await added.Content.ReadFromJsonAsync<AddItemToListResponse>())!.ItemId;
        await SucceedsAsync(child.PatchAsJsonAsync($"{path}/items/{item}/temporal", new { dueDate = "2027-01-04" }));
        var grid = $"/api/families/{lists.Home.Id}/weekly-grid?weekStart=2027-01-04";
        var personal = $"{grid}&personalMemberId={lists.Home.Child.MemberId}";
        (await lists.Client.GetStringAsync(grid)).Should().NotContain("Pebble");
        (await lists.Client.GetStringAsync(personal)).Should().Contain("Pebble");
        (await child.GetStringAsync(personal)).Should().Contain("Pebble");
        (await lists.Home.Adult.Client.GetStringAsync(personal)).Should().NotContain("Pebble");
        (await lists.Client.GetStringAsync($"/api/families/{lists.Home.Id}/members/{lists.Home.Child.MemberId}/agenda?from=2027-01-04&to=2027-01-04")).Should().Contain("Pebble");
        await IsRefusedAsync(lists.Client.DeleteAsync($"{path}/items/{item}"), HttpStatusCode.NotFound);
        await IsRefusedAsync(lists.Home.Adult.Client.GetAsync(path), HttpStatusCode.NotFound);
        await IsRefusedAsync(lists.Client.PatchAsJsonAsync(path, new { isPrivate = false }), HttpStatusCode.NotFound);
    }
}
