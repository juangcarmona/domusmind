using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Calendar;

public sealed class CalendarDbContextModelTests
{
    [Fact]
    public void Module_context_maps_only_its_schema()
    {
        using var db = new CalendarDbContext(CalendarPersistence.Options("Host=localhost;Database=model_only"));

        db.Model.GetEntityTypes()
            .Select(type => type.GetSchema())
            .Should().NotBeEmpty().And.OnlyContain(schema => schema == CalendarDbContext.Schema);
    }

    [Fact]
    public void Module_context_maps_the_seven_calendar_tables()
    {
        using var db = new CalendarDbContext(CalendarPersistence.Options("Host=localhost;Database=model_only"));

        db.Model.GetEntityTypes()
            .Where(type => !type.IsOwned())
            .Select(type => type.GetTableName())
            .Should().BeEquivalentTo(
                "calendar_events", "calendar_subscriptions", "calendar_timeline_notes",
                "external_calendar_connections", "external_calendar_feeds", "external_calendar_entries",
                "external_calendar_oauth_transactions");
    }
}
