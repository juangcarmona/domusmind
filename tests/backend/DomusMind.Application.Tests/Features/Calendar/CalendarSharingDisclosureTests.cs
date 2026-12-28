using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Modules.Calendar;
using FluentAssertions;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class CalendarSharingDisclosureTests
{
    [Theory]
    [InlineData(null, null, null, "normal", null)]
    [InlineData("Work", null, null, "normal", "Work")]
    [InlineData("Work", "full", null, "normal", null)]
    [InlineData(null, "label", "Appointment", "normal", "Appointment")]
    [InlineData("Work", "label", "Personal", "normal", "Personal")]
    [InlineData(null, "full", null, "private", "Busy")]
    [InlineData(null, "full", null, null, "Busy")]
    public void SharingDefaultsOverridesAndProviderPrivacyCompose(
        string? defaultLabel, string? overrideMode, string? overrideLabel, string? sensitivity, string? expected)
    {
        var feed = ExternalCalendarFeed.Create(ExternalCalendarConnectionId.New(), "calendar", "Calendar", true, true, DateTime.UtcNow);
        feed.SetDefaultSharingLabel(defaultLabel, DateTime.UtcNow);
        var entry = new ExternalCalendarEntry
        {
            ProviderSensitivity = sensitivity,
            SharingOverrideMode = overrideMode,
            SharingOverrideLabel = overrideLabel,
        };

        ExternalCalendarDisclosure.ReducedTitle(entry, feed).Should().Be(expected);
    }
}
