using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.Lists.Contracts;
using FluentAssertions;
using static DomusMind.Api.Tests.Lists.Behaviours.ListsHousehold;

namespace DomusMind.Api.Tests.Lists.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class ArchivedListBehaviours(ComposedApp app)
{
    [Fact]
    public async Task Archiving_a_list_keeps_its_items()
    {
        var (lists, id, _) = await ListWithItemsAsync();
        var before = await lists.OpenAsync(id);

        await SucceedsAsync(lists.ArchiveAsync(id));

        (await lists.ActiveListsAsync()).Should().NotContain(list => list.Id == id);
        (await lists.OpenAsync(id)).Items.Should().BeEquivalentTo(before.Items, options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task The_archived_lists_of_the_household_can_be_found_and_opened()
    {
        var (lists, id, _) = await ListWithItemsAsync();
        var active = await lists.CreateListAsync("Camping");
        (await lists.ArchivedListsAsync()).Should().BeEmpty();
        await SucceedsAsync(lists.ArchiveAsync(id));

        (await lists.ArchivedListsAsync()).Should().ContainSingle()
            .Which.Should().Match<ListSummary>(list => list.Id == id && list.Name == "Weekly shopping" && list.UncheckedCount == 1);
        (await lists.OpenAsync(id)).IsArchived.Should().BeTrue();
        (await lists.OpenAsync(active)).IsArchived.Should().BeFalse();
    }

    [Fact]
    public async Task The_archived_lists_of_another_household_are_refused()
    {
        var (lists, id, _) = await ListWithItemsAsync();
        await SucceedsAsync(lists.ArchiveAsync(id));
        var others = await CreateAsync(app);

        await IsRefusedAsync(others.Client.GetAsync($"/api/shared-lists/family/{lists.Home.Id}?archivedOnly=true"), HttpStatusCode.Forbidden);

        (await others.ArchivedListsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Archiving_an_archived_list_is_rejected()
    {
        var (lists, id, _) = await ListWithItemsAsync();
        await SucceedsAsync(lists.ArchiveAsync(id));

        await IsRefusedAsync(lists.ArchiveAsync(id), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Restoring_a_list_brings_it_back_unchanged()
    {
        var (lists, id, _) = await ListWithItemsAsync();
        var before = await lists.OpenAsync(id);
        await SucceedsAsync(lists.ArchiveAsync(id));

        await SucceedsAsync(lists.RestoreAsync(id));

        (await lists.ActiveListsAsync()).Should().Contain(list => list.Id == id);
        (await lists.ArchivedListsAsync()).Should().BeEmpty();
        (await lists.OpenAsync(id)).Should().BeEquivalentTo(before, options => options.WithStrictOrdering());
        await SucceedsAsync(lists.SendAddAsync(id, "Bread"));
    }

    [Fact]
    public async Task A_list_that_is_not_archived_cannot_be_restored()
    {
        var (lists, id, _) = await ListWithItemsAsync();
        var before = await lists.OpenAsync(id);

        await IsRefusedAsync(lists.RestoreAsync(id), HttpStatusCode.BadRequest);

        (await lists.ActiveListsAsync()).Should().Contain(list => list.Id == id);
        (await lists.OpenAsync(id)).Should().BeEquivalentTo(before, options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task An_archived_list_refuses_a_new_item()
    {
        var (lists, id, _) = await ListWithItemsAsync();
        await SucceedsAsync(lists.ArchiveAsync(id));
        var archived = await lists.OpenAsync(id);

        await IsRefusedAsync(lists.SendAddAsync(id, "Bread"), HttpStatusCode.Conflict);

        (await lists.OpenAsync(id)).Should().BeEquivalentTo(archived, options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task An_archived_list_refuses_to_check_an_item()
    {
        var (lists, id, unchecked_) = await ListWithItemsAsync();
        await SucceedsAsync(lists.ArchiveAsync(id));
        var archived = await lists.OpenAsync(id);

        await IsRefusedAsync(lists.ToggleAsync(id, unchecked_), HttpStatusCode.Conflict);

        (await lists.OpenAsync(id)).Should().BeEquivalentTo(archived, options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task An_archived_list_refuses_every_other_change_to_its_items()
    {
        var (lists, id, item) = await ListWithItemsAsync();
        await SucceedsAsync(lists.ArchiveAsync(id));
        var archived = await lists.OpenAsync(id);
        var reversed = archived.Items.Select(i => i.ItemId).Reverse().ToArray();

        await IsRefusedAsync(lists.UpdateAsync(id, item, "Oat milk", null, null), HttpStatusCode.Conflict);
        await IsRefusedAsync(lists.RemoveAsync(id, item), HttpStatusCode.Conflict);
        await IsRefusedAsync(lists.ReorderAsync(id, reversed), HttpStatusCode.Conflict);
        await IsRefusedAsync(lists.StarAsync(id, item), HttpStatusCode.Conflict);
        await IsRefusedAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(Household.Day, null, null)), HttpStatusCode.Conflict);
        await IsRefusedAsync(lists.ClearScheduleAsync(id, item), HttpStatusCode.Conflict);

        (await lists.OpenAsync(id)).Should().BeEquivalentTo(archived, options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task An_archived_list_refuses_changes_to_the_list_itself()
    {
        var lists = await CreateAsync(app);
        var plan = await lists.Home.PlanAsync(lists.Home.Manager);
        var id = await lists.CreateListAsync("Dentist papers", plan);
        await SucceedsAsync(lists.ArchiveAsync(id));
        var archived = await lists.OpenAsync(id);

        UpdateListRequest[] changes =
        [
            new("Papers for the dentist", null, false, null, false, null, null, false),
            new(null, Guid.NewGuid(), false, null, false, null, null, false),
            new(null, null, false, null, true, null, null, false),
            new(null, null, false, null, false, "shopping", null, false),
            new(null, null, false, null, false, null, "#A9BCF5", false),
        ];
        foreach (var change in changes)
            await IsRefusedAsync(lists.Client.PatchAsJsonAsync($"/api/shared-lists/{id}", change), HttpStatusCode.Conflict);
        await IsRefusedAsync(lists.Client.PatchAsJsonAsync($"/api/shared-lists/{id}/name", new RenameListRequest("Papers for the dentist")), HttpStatusCode.Conflict);
        await IsRefusedAsync(lists.Client.PatchAsJsonAsync($"/api/shared-lists/{id}/link", new LinkListRequest("CalendarEvent", plan)), HttpStatusCode.Conflict);
        await IsRefusedAsync(lists.Client.DeleteAsync($"/api/shared-lists/{id}/link"), HttpStatusCode.Conflict);
        (await lists.OpenAsync(id)).Should().BeEquivalentTo(archived, options => options.WithStrictOrdering());

        await SucceedsAsync(lists.RestoreAsync(id));
        await SucceedsAsync(lists.UpdateListAsync(id, "Papers for the dentist"));
    }

    [Fact]
    public async Task The_dated_items_of_a_list_leave_the_Agenda_while_it_is_archived()
    {
        var (lists, id, item) = await ListWithItemsAsync();
        await SucceedsAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(Household.Day, null, null)));
        (await lists.AgendaDaysAsync(item, Household.Day)).Should().Equal(Household.Day);
        (await lists.MemberAgendaDaysAsync(item, Household.Day, Household.Day)).Should().Equal(Household.Day);

        await SucceedsAsync(lists.ArchiveAsync(id));
        (await lists.AgendaDaysAsync(item, Household.Day)).Should().BeEmpty();
        (await lists.MemberAgendaDaysAsync(item, Household.Day, Household.Day)).Should().BeEmpty();

        await SucceedsAsync(lists.RestoreAsync(id));
        (await lists.AgendaDaysAsync(item, Household.Day)).Should().Equal(Household.Day);
        (await lists.MemberAgendaDaysAsync(item, Household.Day, Household.Day)).Should().Equal(Household.Day);
    }

    private async Task<(ListsHousehold Lists, Guid List, Guid UncheckedItem)> ListWithItemsAsync()
    {
        var lists = await CreateAsync(app);
        var id = await lists.CreateListAsync();
        var milk = await lists.AddAsync(id, "Milk", "2 l", "Semi-skimmed");
        await SucceedsAsync(lists.ToggleAsync(id, await lists.AddAsync(id, "Eggs")));
        return (lists, id, milk);
    }
}
