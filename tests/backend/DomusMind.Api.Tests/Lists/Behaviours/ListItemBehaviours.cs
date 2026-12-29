using System.Net;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.Lists.Contracts;
using FluentAssertions;
using static DomusMind.Api.Tests.Lists.Behaviours.ListsHousehold;

namespace DomusMind.Api.Tests.Lists.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class ListItemBehaviours(ComposedApp app)
{
    [Fact]
    public async Task Adding_an_item_appends_it_unchecked()
    {
        var lists = await CreateAsync(app);
        var id = await lists.CreateListAsync();
        var first = await lists.AddAsync(id, "Milk");
        var second = await lists.AddAsync(id, "Bread");
        await lists.AddAsync(id, "Eggs");
        await SucceedsAsync(lists.RemoveAsync(id, first));
        await SucceedsAsync(lists.RemoveAsync(id, second));

        var added = await lists.AddAsync(id, "Apples");

        var items = (await lists.OpenAsync(id)).Items;
        items.Select(item => item.Name).Should().Equal("Eggs", "Apples");
        items.Select(item => item.Order).Should().OnlyHaveUniqueItems();
        items.Single(item => item.ItemId == added).Checked.Should().BeFalse();
    }

    [Fact]
    public async Task Checking_an_item_keeps_it_in_the_list()
    {
        var (lists, id, item) = await ListWithItemAsync();

        await SucceedsAsync(lists.ToggleAsync(id, item));

        (await lists.ItemAsync(id, item)).Checked.Should().BeTrue();
    }

    [Fact]
    public async Task Unchecking_an_item_makes_it_relevant_again()
    {
        var (lists, id, item) = await ListWithItemAsync();
        await SucceedsAsync(lists.ToggleAsync(id, item));
        (await lists.OpenAsync(id)).UncheckedCount.Should().Be(0);

        await SucceedsAsync(lists.ToggleAsync(id, item));

        (await lists.ItemAsync(id, item)).Checked.Should().BeFalse();
        (await lists.OpenAsync(id)).UncheckedCount.Should().Be(1);
    }

    [Fact]
    public async Task Renaming_an_item_leaves_its_other_capabilities_unchanged()
    {
        var (lists, id, item) = await ListWithItemAsync();
        await SucceedsAsync(lists.ToggleAsync(id, item));
        await SucceedsAsync(lists.StarAsync(id, item));
        await SucceedsAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(Household.Day, null, "Weekly:3")));
        var before = await lists.ItemAsync(id, item);

        await SucceedsAsync(lists.UpdateAsync(id, item, "Oat milk", before.Quantity, before.Note));

        (await lists.ItemAsync(id, item)).Should().BeEquivalentTo(before with { Name = "Oat milk" });
    }

    [Fact]
    public async Task Clearing_the_quantity_of_an_item()
    {
        var (lists, id, item) = await ListWithItemAsync();
        var before = await lists.ItemAsync(id, item);
        before.Quantity.Should().Be("2 l");

        await SucceedsAsync(lists.UpdateAsync(id, item, before.Name, null, before.Note));

        (await lists.ItemAsync(id, item)).Should().BeEquivalentTo(before with { Quantity = null });
    }

    [Fact]
    public async Task Removing_an_item_leaves_the_others_unchanged()
    {
        var (lists, id, item) = await ListWithItemAsync();
        await SucceedsAsync(lists.ToggleAsync(id, await lists.AddAsync(id, "Eggs", "12", "Large")));
        await lists.AddAsync(id, "Bread");
        var others = (await lists.OpenAsync(id)).Items.Where(other => other.ItemId != item).ToArray();

        await SucceedsAsync(lists.RemoveAsync(id, item));

        (await lists.OpenAsync(id)).Items.Should().BeEquivalentTo(others, options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Starring_an_item_changes_nothing_else()
    {
        var (lists, id, item) = await ListWithItemAsync();
        var before = await lists.ItemAsync(id, item);
        before.Importance.Should().BeFalse();

        await SucceedsAsync(lists.StarAsync(id, item));

        (await lists.ItemAsync(id, item)).Should().BeEquivalentTo(before with { Importance = true });
    }

    [Fact]
    public async Task Starring_a_starred_item_is_harmless()
    {
        var (lists, id, item) = await ListWithItemAsync();
        await SucceedsAsync(lists.StarAsync(id, item));
        var before = await lists.ItemAsync(id, item);

        await SucceedsAsync(lists.StarAsync(id, item));

        (await lists.ItemAsync(id, item)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Reordering_changes_only_positions()
    {
        var (lists, id, milk) = await ListWithItemAsync();
        var eggs = await lists.AddAsync(id, "Eggs", "12");
        var bread = await lists.AddAsync(id, "Bread");
        await SucceedsAsync(lists.ToggleAsync(id, eggs));
        var before = (await lists.OpenAsync(id)).Items.ToDictionary(item => item.ItemId);

        await SucceedsAsync(lists.ReorderAsync(id, bread, milk, eggs));

        var after = (await lists.OpenAsync(id)).Items;
        after.Select(item => item.ItemId).Should().Equal(bread, milk, eggs);
        after.Should().AllSatisfy(item => item.Should().BeEquivalentTo(before[item.ItemId], options => options.Excluding(field => field.Order)));
    }

    [Fact]
    public async Task A_new_order_that_omits_an_item_is_rejected()
    {
        var (lists, id, milk) = await ListWithItemAsync();
        await lists.AddAsync(id, "Eggs");
        var bread = await lists.AddAsync(id, "Bread");
        var before = await lists.OpenAsync(id);

        await IsRefusedAsync(lists.ReorderAsync(id, bread, milk), HttpStatusCode.BadRequest);

        (await lists.OpenAsync(id)).Items.Should().BeEquivalentTo(before.Items, options => options.WithStrictOrdering());
    }

    private async Task<(ListsHousehold Lists, Guid List, Guid Item)> ListWithItemAsync()
    {
        var lists = await CreateAsync(app);
        var id = await lists.CreateListAsync();
        return (lists, id, await lists.AddAsync(id, "Milk", "2 l", "Semi-skimmed"));
    }
}
