using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.Lists.Contracts;
using FluentAssertions;
using static DomusMind.Api.Tests.Lists.Behaviours.ListsHousehold;

namespace DomusMind.Api.Tests.Lists.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class ListItemRepeatBehaviours(ComposedApp app)
{
    [Fact]
    public async Task A_monthly_item_appears_once_a_month_from_its_due_date()
    {
        var (lists, item) = await RepeatedItemAsync(new(2027, 3, 10), "Monthly");

        await AppearsOnAsync(lists, item, new(2027, 2, 1), new(2027, 4, 30), new(2027, 3, 10), new(2027, 4, 10));
    }

    [Fact]
    public async Task A_monthly_item_of_the_31st_without_an_answer_uses_the_last_day_of_a_shorter_month()
    {
        var (lists, item) = await RepeatedItemAsync(new(2027, 1, 31), "Monthly");

        await AppearsOnAsync(lists, item, new(2027, 2, 1), new(2027, 3, 31), new(2027, 2, 28), new(2027, 3, 31));
    }

    [Fact]
    public async Task A_yearly_item_appears_once_a_year()
    {
        var (lists, item) = await RepeatedItemAsync(new(2027, 3, 10), "Yearly");

        await AppearsOnAsync(lists, item, new(2027, 3, 1), new(2027, 3, 31), new DateOnly(2027, 3, 10));
        await AppearsOnAsync(lists, item, new(2028, 3, 1), new(2028, 3, 31), new DateOnly(2028, 3, 10));
    }

    [Fact]
    public async Task A_repeat_without_a_due_date_starts_on_the_day_it_was_set()
    {
        var before = DateOnly.FromDateTime(DateTime.UtcNow);
        var (lists, item) = await RepeatedItemAsync(null, "Monthly");
        var after = DateOnly.FromDateTime(DateTime.UtcNow);

        var days = await lists.AgendaDaysAsync(item, before.AddDays(-14), before.AddMonths(1).AddDays(3));

        days.Should().HaveCount(2);
        days[0].Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
        days[1].Should().Be(days[0].AddMonths(1));
        (await lists.MemberAgendaDaysAsync(item, before.AddDays(-14), before.AddMonths(1).AddDays(3))).Should().Equal(days);
    }

    [Fact]
    public async Task Another_change_of_the_item_does_not_move_its_repeat()
    {
        var (lists, item) = await RepeatedItemAsync(new(2027, 3, 10), "Monthly");
        var id = (await lists.ActiveListsAsync()).Single().Id;

        await SucceedsAsync(lists.UpdateAsync(id, item, "Pay the rent and the garage", null, null));
        await SucceedsAsync(lists.ToggleAsync(id, item));

        await AppearsOnAsync(lists, item, new(2027, 4, 1), new(2027, 4, 30), new DateOnly(2027, 4, 10));
    }

    [Fact]
    public async Task A_monthly_item_of_the_31st_follows_the_answer_of_the_person()
    {
        var (lists, last) = await RepeatedItemAsync(new(2027, 1, 31), "Monthly:last");
        await AppearsOnAsync(lists, last, new(2027, 2, 1), new(2027, 4, 30), new(2027, 2, 28), new(2027, 3, 31), new(2027, 4, 30));

        var (others, skip) = await RepeatedItemAsync(new(2027, 1, 31), "Monthly:skip");
        await AppearsOnAsync(others, skip, new(2027, 2, 1), new(2027, 4, 30), new DateOnly(2027, 3, 31));
    }

    [Fact]
    public async Task A_yearly_item_of_29_February_follows_the_answer_of_the_person()
    {
        var (lists, last) = await RepeatedItemAsync(new(2028, 2, 29), "Yearly:last");
        await AppearsOnAsync(lists, last, new(2029, 2, 1), new(2029, 3, 7), new DateOnly(2029, 2, 28));

        var (others, skip) = await RepeatedItemAsync(new(2028, 2, 29), "Yearly:skip");
        await AppearsOnAsync(others, skip, new(2029, 2, 1), new(2029, 3, 7));
        await AppearsOnAsync(others, skip, new(2032, 2, 9), new(2032, 3, 7), new DateOnly(2032, 2, 29));
    }

    [Fact]
    public async Task An_answer_goes_away_with_the_day_that_needed_it()
    {
        var (lists, item) = await RepeatedItemAsync(new(2027, 1, 31), "Monthly:last");
        var id = (await lists.ActiveListsAsync()).Single().Id;

        await SucceedsAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(new(2027, 1, 10), null, null)));

        (await lists.ItemAsync(id, item)).Repeat.Should().Be("Monthly");
        await AppearsOnAsync(lists, item, new(2027, 2, 1), new(2027, 3, 14), new(2027, 2, 10), new(2027, 3, 10));
    }

    /// <summary>The household view and the agenda of a member must agree, so both are read.</summary>
    private static async Task AppearsOnAsync(ListsHousehold lists, Guid item, DateOnly from, DateOnly to, params DateOnly[] days)
    {
        (await lists.AgendaDaysAsync(item, from, to)).Should().Equal(days);
        (await lists.MemberAgendaDaysAsync(item, from, to)).Should().Equal(days);
    }

    private async Task<(ListsHousehold Lists, Guid Item)> RepeatedItemAsync(DateOnly? dueDate, string repeat)
    {
        var lists = await CreateAsync(app);
        var id = await lists.CreateListAsync("Payments");
        var item = await lists.AddAsync(id, "Pay the rent");
        await SucceedsAsync(lists.ScheduleAsync(id, item, new SetItemTemporalRequest(dueDate, null, repeat)));
        return (lists, item);
    }
}
