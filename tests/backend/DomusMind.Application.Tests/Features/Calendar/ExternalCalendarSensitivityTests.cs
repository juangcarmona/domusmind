using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Integrations;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class ExternalCalendarSensitivityTests
{
    [Fact]
    public async Task SyncPersistsProviderSensitivityWithoutReplacingTheEvent()
    {
        var db = new CalendarDbContext(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var now = DateTime.UtcNow;
        var connectionId = ExternalCalendarConnectionId.New();
        var connection = ExternalCalendarConnection.Connect(connectionId, FamilyId.New(), MemberId.New(),
            ExternalCalendarProvider.Microsoft, "account", "member@example.com", null, null, now);
        var feed = ExternalCalendarFeed.Create(connectionId, "calendar", "Calendar", true, true, now);
        var providerEvent = new ExternalCalendarProviderEvent("event", null, null, "Appointment", now, null,
            false, null, null, "confirmed", null, null, false, Sensitivity: "normal");

        await ExternalCalendarEntryApplier.ApplyAsync(db, connection, feed, providerEvent, now, CancellationToken.None);
        await db.SaveChangesAsync();
        var original = await db.Set<ExternalCalendarEntry>().SingleAsync();
        original.SharingOverrideMode = "label";
        original.SharingOverrideLabel = "Work";
        await db.SaveChangesAsync();

        await ExternalCalendarEntryApplier.ApplyAsync(db, connection, feed,
            providerEvent with { Sensitivity = "private" }, now.AddMinutes(1), CancellationToken.None);
        await db.SaveChangesAsync();
        var updated = await db.Set<ExternalCalendarEntry>().SingleAsync();

        updated.Id.Should().Be(original.Id);
        updated.Title.Should().Be("Appointment");
        updated.ProviderSensitivity.Should().Be("private");
        updated.SharingOverrideMode.Should().Be("label");
        updated.SharingOverrideLabel.Should().Be("Work");

        await ExternalCalendarEntryApplier.ApplyAsync(db, connection, feed,
            providerEvent with { Sensitivity = null }, now.AddMinutes(2), CancellationToken.None);
        await db.SaveChangesAsync();
        updated.ProviderSensitivity.Should().BeNull("an omitted provider sensitivity must remain unknown");
    }
}
