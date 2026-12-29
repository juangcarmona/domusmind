using DomusMind.Application.Temporal;
using FluentAssertions;

namespace DomusMind.Application.Tests.Features.Temporal;

public sealed class RepeatExpansionTests
{
    [Theory]
    [InlineData("Daily", "2027-03-10", "2027-03-08", "2027-03-12", "2027-03-10,2027-03-11,2027-03-12")]
    [InlineData("Weekly:1,3", "2027-03-09", "2027-03-08", "2027-03-15", "2027-03-10,2027-03-15")]
    [InlineData("Monthly", "2028-01-31", "2028-02-01", "2028-04-30", "2028-02-29,2028-03-31,2028-04-30")]
    [InlineData("Yearly", "2028-02-29", "2029-01-01", "2029-12-31", "2029-02-28")]
    [InlineData("Yearly", "2028-02-29", "2032-01-01", "2032-12-31", "2032-02-29")]
    [InlineData("Weekly", "2027-03-10", "2027-03-08", "2027-03-15", "")]
    [InlineData("Unknown", "2027-03-10", "2027-03-08", "2027-03-15", "")]
    [InlineData(null, "2027-03-10", "2027-03-08", "2027-03-15", "")]
    public void Gives_the_days_of_the_repeat_inside_the_window(string? repeat, string startsOn, string from, string to, string expected)
    {
        var days = RepeatExpansion.GetFireDates(repeat, DateOnly.Parse(startsOn), DateOnly.Parse(from), DateOnly.Parse(to));

        string.Join(',', days.Select(day => day.ToString("yyyy-MM-dd"))).Should().Be(expected);
    }

    [Fact]
    public void An_item_appears_once_a_day_through_its_due_date_and_its_repeat_but_not_on_the_day_of_its_reminder()
    {
        DateOnly Day(int day) => new(2027, 3, day);

        RepeatExpansion.GetUntimedDays(Day(10), Day(11), "Daily", Day(10), Day(8), Day(13)).Should().Equal(Day(10), Day(12), Day(13));
        RepeatExpansion.GetUntimedDays(Day(20), null, null, Day(20), Day(8), Day(13)).Should().BeEmpty();
    }

    [Fact]
    public void Accepts_a_window_that_ends_on_the_last_possible_day() =>
        RepeatExpansion.FiresInWindow("Monthly", new(2027, 3, 10), new(2027, 3, 11), DateOnly.MaxValue).Should().BeTrue();
}
