using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Running;
using FluentAssertions;

namespace DomusMind.Agents.Host.Tests;

public sealed class AgendaCalendarCoverageTests
{
    [Fact]
    public void Hosted_exclusion_is_reported_even_on_an_empty_day()
    {
        var response = new AgendaReadToolResponse(new DateOnly(2027, 1, 18), [], false) { GoogleCalendarsExcluded = true };
        DirectAgendaAnswer.Format(response, false).Should().Contain("requires the local model");
        DirectAgendaAnswer.Format(response, true).Should().Contain("requiere el modelo local");
    }

    [Theory]
    [InlineData(true, "sin actualizar")]
    [InlineData(false, "not updated")]
    public void Empty_days_still_report_calendar_failures(bool spanish, string notice)
    {
        var response = new AgendaReadToolResponse(new DateOnly(2027, 1, 18), [], false)
        {
            CalendarsNotUpdated = ["Morgan"],
        };
        DirectAgendaAnswer.Format(response, spanish).Should().Contain(notice).And.Contain("Morgan");
    }
}
