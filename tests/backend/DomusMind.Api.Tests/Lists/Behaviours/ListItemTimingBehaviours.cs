using System.Net;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.Lists.Contracts;
using FluentAssertions;
using static DomusMind.Api.Tests.Lists.Behaviours.ListsHousehold;

namespace DomusMind.Api.Tests.Lists.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class ListItemTimingBehaviours(ComposedApp app)
{
    private static readonly DateOnly Wednesday = Household.Day;
    private static readonly DateOnly Monday = Wednesday.AddDays(-2);

    [Fact]
    public async Task A_due_date_puts_the_item_in_the_Agenda_without_making_it_a_task()
    {
        var (lists, id, item) = await ListWithItemAsync();

        await SucceedsAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(Wednesday, null, null)));

        (await lists.AgendaDaysAsync(item, Monday)).Should().Equal(Wednesday);
        (await lists.AgendaAsync(Wednesday)).Tasks.Should().BeEmpty();
        (await lists.OpenAsync(id)).Items.Should().ContainSingle(other => other.ItemId == item);
    }

    [Fact]
    public async Task A_reminder_alone_is_enough_to_appear_in_the_Agenda()
    {
        var (lists, id, item) = await ListWithItemAsync();
        var reminder = new DateTimeOffset(Wednesday.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

        await SucceedsAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(null, reminder, null)));

        (await lists.AgendaDaysAsync(item, Monday)).Should().Equal(Wednesday);
        var shown = (await lists.AgendaAsync(Wednesday)).ListItems.Single();
        shown.DueDate.Should().BeNull();
        DateTimeOffset.Parse(shown.Reminder!).Should().Be(reminder);
    }

    [Fact]
    public async Task A_repeat_rule_alone_is_enough_to_appear_on_each_occurrence()
    {
        var (lists, id, item) = await ListWithItemAsync();

        await SucceedsAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(null, null, "Weekly:1,3")));

        (await lists.AgendaDaysAsync(item, Monday)).Should().Equal(Monday, Wednesday);
        (await lists.AgendaDaysAsync(item, Monday.AddDays(7))).Should().Equal(Monday.AddDays(7), Wednesday.AddDays(7));
    }

    [Fact]
    public async Task Clearing_the_timing_takes_an_item_out_of_the_Agenda_and_keeps_the_rest()
    {
        var (lists, id, item) = await ListWithItemAsync();
        await SucceedsAsync(lists.StarAsync(id, item));
        await SucceedsAsync(lists.ToggleAsync(id, item));
        var untimed = await lists.ItemAsync(id, item);
        await SucceedsAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(Wednesday,
            new DateTimeOffset(Monday.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero), null)));
        (await lists.AgendaDaysAsync(item, Monday)).Should().Equal(Monday, Wednesday);

        await SucceedsAsync(lists.ClearScheduleAsync(id, item));

        (await lists.AgendaDaysAsync(item, Monday)).Should().BeEmpty();
        (await lists.ItemAsync(id, item)).Should().BeEquivalentTo(untimed);
    }

    [Fact]
    public async Task Removing_only_the_due_date_keeps_the_repeat()
    {
        var (lists, id, item) = await ListWithItemAsync();
        await SucceedsAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(Wednesday, null, "Weekly:1")));
        (await lists.AgendaDaysAsync(item, Monday, Monday.AddDays(13))).Should().Equal(Wednesday, Monday.AddDays(7));

        await SucceedsAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(null, null, null, ClearDueDate: true)));

        var after = await lists.ItemAsync(id, item);
        after.DueDate.Should().BeNull();
        after.Repeat.Should().Be("Weekly:1");
        (await lists.AgendaDaysAsync(item, Monday, Monday.AddDays(13))).Should().Equal(Monday, Monday.AddDays(7));
    }

    [Fact]
    public async Task Clearing_the_timing_of_an_item_without_any_is_safe()
    {
        var (lists, id, item) = await ListWithItemAsync();
        var before = await lists.ItemAsync(id, item);

        await SucceedsAsync(lists.ClearScheduleAsync(id, item));

        (await lists.ItemAsync(id, item)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Removing_a_dated_item_takes_it_out_of_the_Agenda()
    {
        var (lists, id, item) = await ListWithItemAsync();
        await SucceedsAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(Wednesday, null, null)));
        (await lists.AgendaDaysAsync(item, Monday)).Should().Equal(Wednesday);

        await SucceedsAsync(lists.RemoveAsync(id, item));

        (await lists.AgendaDaysAsync(item, Monday)).Should().BeEmpty();
    }

    private async Task<(ListsHousehold Lists, Guid List, Guid Item)> ListWithItemAsync()
    {
        var lists = await CreateAsync(app);
        var id = await lists.CreateListAsync();
        return (lists, id, await lists.AddAsync(id, "Milk", "2 l", "Semi-skimmed"));
    }
}
