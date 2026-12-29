using System.Net;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.Lists.Contracts;
using FluentAssertions;
using static DomusMind.Api.Tests.Lists.Behaviours.ListsHousehold;

namespace DomusMind.Api.Tests.Lists.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class ListCollectionBehaviours(ComposedApp app)
{
    [Fact]
    public async Task Creating_a_list_with_a_name_only()
    {
        var lists = await CreateAsync(app);

        var id = await lists.CreateListAsync("Camping");

        (await lists.ActiveListsAsync()).Should().ContainSingle(list => list.Id == id && list.Name == "Camping");
        (await lists.OpenAsync(id)).Items.Should().BeEmpty();
        await SucceedsAsync(lists.SendAddAsync(id, "Tent"));
    }

    [Fact]
    public async Task Creating_a_list_linked_to_a_plan_keeps_list_semantics()
    {
        var lists = await CreateAsync(app);
        var plan = await lists.Home.PlanAsync(lists.Home.Manager);

        var id = await lists.CreateListAsync("Dentist papers", plan);
        await lists.AddAsync(id, "Insurance card");

        (await lists.OpenAsync(id)).LinkedPlanId.Should().Be(plan);
        var day = await lists.AgendaAsync(Household.Day);
        day.Tasks.Should().BeEmpty();
        day.ListItems.Should().BeEmpty("the item has no date of its own");
        day.Events.Should().ContainSingle(entry => entry.EventId == plan);
    }

    [Fact]
    public async Task The_active_lists_show_their_unchecked_counts()
    {
        var lists = await CreateAsync(app);
        var shopping = await lists.CreateListAsync("Shopping");
        var camping = await lists.CreateListAsync("Camping");
        var archived = await lists.CreateListAsync("Old list");
        await lists.AddAsync(shopping, "Milk");
        await lists.AddAsync(shopping, "Bread");
        await SucceedsAsync(lists.ToggleAsync(shopping, await lists.AddAsync(shopping, "Eggs")));
        await SucceedsAsync(lists.ArchiveAsync(archived));

        var active = await lists.ActiveListsAsync();

        active.Select(list => (list.Id, list.Name, list.UncheckedCount)).Should()
            .BeEquivalentTo([(shopping, "Shopping", 2), (camping, "Camping", 0)]);
    }

    [Fact]
    public async Task Renaming_a_list_changes_only_its_name()
    {
        var lists = await CreateAsync(app);
        var plan = await lists.Home.PlanAsync(lists.Home.Manager);
        var id = await lists.CreateListAsync("Shoping", plan);
        await lists.AddAsync(id, "Milk", "2 l", "Semi-skimmed");
        var before = await lists.OpenAsync(id);

        await SucceedsAsync(lists.UpdateListAsync(id, name: "Shopping"));

        (await lists.OpenAsync(id)).Should().BeEquivalentTo(before with { Name = "Shopping" });
    }

    [Fact]
    public async Task Clearing_the_link_to_a_plan_leaves_the_items_untouched()
    {
        var lists = await CreateAsync(app);
        var id = await lists.CreateListAsync("Dentist papers", await lists.Home.PlanAsync(lists.Home.Manager));
        await SucceedsAsync(lists.ToggleAsync(id, await lists.AddAsync(id, "Insurance card")));
        await lists.AddAsync(id, "X-ray", "1", "In the blue folder");
        var before = await lists.OpenAsync(id);

        await SucceedsAsync(lists.UpdateListAsync(id, clearPlan: true));

        var after = await lists.OpenAsync(id);
        after.LinkedPlanId.Should().BeNull();
        after.Items.Should().BeEquivalentTo(before.Items);
    }

    [Fact]
    public async Task Deleting_an_archived_list_removes_it_from_the_archive()
    {
        var lists = await CreateAsync(app);
        var id = await lists.CreateListAsync();
        await SucceedsAsync(lists.ArchiveAsync(id));

        await SucceedsAsync(lists.Client.DeleteAsync($"/api/shared-lists/{id}"));

        (await lists.ArchivedListsAsync()).Should().BeEmpty();
        await IsRefusedAsync(lists.Client.GetAsync($"/api/shared-lists/{id}"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Deleting_a_list_removes_it_and_its_items()
    {
        var lists = await CreateAsync(app);
        var id = await lists.CreateListAsync();
        await SucceedsAsync(lists.ScheduleAsync(id, await lists.AddAsync(id, "Milk"), new SetItemTemporalRequest(Household.Day, null, null)));

        await SucceedsAsync(lists.Client.DeleteAsync($"/api/shared-lists/{id}"));

        (await lists.ActiveListsAsync()).Should().NotContain(list => list.Id == id);
        await IsRefusedAsync(lists.Client.GetAsync($"/api/shared-lists/{id}"), HttpStatusCode.NotFound);
        await IsRefusedAsync(lists.RestoreAsync(id), HttpStatusCode.NotFound);
        (await lists.AgendaAsync(Household.Day)).ListItems.Should().BeEmpty();
    }
}
