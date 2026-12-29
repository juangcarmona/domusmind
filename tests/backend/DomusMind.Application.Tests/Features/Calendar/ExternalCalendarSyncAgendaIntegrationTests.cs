using DomusMind.Application.Tests.Features.Lists;
using DomusMind.Modules.Calendar.Integrations;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class ExternalCalendarSyncAgendaIntegrationTests
{
    private static CalendarDbContext CreateDb()
        => new(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task SyncThenGetMemberAgenda_WhenExternalEventImported_ReturnsReadOnlyAgendaItem()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        var connectionId = ExternalCalendarConnectionId.New();
        // The synchronizer uses the real clock to establish its bounded window.
        var now = DateTime.UtcNow.Date.AddHours(12);

        var family = DomusMind.Domain.Family.Family.Create(
            familyId, FamilyName.Create("Calendar integration family"), null, now);
        family.AddMember(memberId, MemberName.Create("Calendar member"), MemberRole.Adult, now);
        TestCalendar.Household(db).Add(family);
        await db.SaveChangesAsync();

        var connection = ExternalCalendarConnection.Connect(
            connectionId,
            familyId,
            memberId,
            ExternalCalendarProvider.Microsoft,
            "provider-account",
            "member@outlook.com",
            "Member Outlook",
            "common",
            now);

        var feed = ExternalCalendarFeed.Create(
            connectionId,
            "cal-1",
            "Calendar",
            true,
            true,
            now);

        db.Set<ExternalCalendarConnection>().Add(connection);
        db.Set<ExternalCalendarFeed>().Add(feed);
        db.SetExternalCalendarConnectionAuthMaterial(connection, "enc-token", "Calendars.Read");
        await db.SaveChangesAsync();
        connection.ClearDomainEvents();

        var syncHandler = new SyncExternalCalendarConnection.Handler(
            db,
            new StubCalendarEventLogWriter(),
            new StubCalendarAuthorizationService(),
            new ConnectionOwnerTestReader(db),
            new TestAuthService("access-token"),
            new TestProviderClient(now.AddHours(2)),
            new TestLeaseService(),
            NullLogger<SyncExternalCalendarConnection.Handler>.Instance);

        await syncHandler.Handle(
            new SyncExternalCalendarConnection.Command(
                familyId.Value,
                memberId.Value,
                connectionId.Value,
                "manual",
                Guid.NewGuid()),
            CancellationToken.None);

        var agendaHandler = new GetMemberAgenda.Handler(
            db,
            TestCalendar.Household(db),
            new StubCalendarAuthorizationService(),
            TestLists.Reader(db));

        var from = now.ToString("yyyy-MM-dd");
        var to = now.ToString("yyyy-MM-dd");

        var agenda = await agendaHandler.Handle(
            new GetMemberAgenda.Query(familyId.Value, memberId.Value, from, to, Guid.NewGuid()),
            CancellationToken.None);

        var imported = agenda.Items
            .Should().ContainSingle(i => i.Type == "external-calendar-entry")
            .Which;

        imported.OriginalTimezone.Should().Be("Europe/Madrid");
        imported.IsReadOnly.Should().BeTrue();
        imported.ProviderLabel.Should().Be("Outlook");
        imported.OpenInProviderUrl.Should().NotBeNullOrWhiteSpace();
    }

    private sealed class TestAuthService : IExternalCalendarAuthService
    {
        private readonly string? _accessToken;

        public TestAuthService(string? accessToken)
        {
            _accessToken = accessToken;
        }

        public Task<string?> CreateAuthorizationUrlAsync(Guid familyId, Guid memberId, Guid requestedByUserId, string redirectUri, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(null);

        public Task<ExternalCalendarProviderAccount> ExchangeAuthorizationCodeAsync(
            string authorizationCode,
            string state,
            Guid familyId,
            Guid memberId,
            Guid requestedByUserId,
            string redirectUri,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<string?> GetAccessTokenAsync(Guid connectionId, CancellationToken cancellationToken = default)
            => Task.FromResult(_accessToken);

        public Task RevokeAsync(Guid connectionId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class TestProviderClient : IExternalCalendarProviderClient
    {
        private readonly DateTime _start;

        public TestProviderClient(DateTime start)
        {
            _start = start;
        }

        public Task<IReadOnlyCollection<ExternalCalendarProviderCalendar>> GetCalendarsAsync(
            string accessToken,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<ExternalCalendarProviderCalendar>>([]);

        public async IAsyncEnumerable<ExternalCalendarProviderDeltaPage> GetInitialEventsAsync(
            string accessToken,
            string calendarId,
            DateTime windowStartUtc,
            DateTime windowEndUtc,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            yield return new ExternalCalendarProviderDeltaPage(
                [
                    new ExternalCalendarProviderEvent(
                        "evt-1",
                        null,
                        null,
                        "Imported Outlook Event",
                        _start,
                        _start.AddHours(1),
                        false,
                        "Room 1",
                        null,
                        "confirmed",
                        "https://outlook.office.com/calendar/item/1",
                        DateTime.UtcNow,
                        false,
                        "Europe/Madrid",
                        "normal")
                ],
                "delta-token",
                true);

            await Task.CompletedTask;
        }

        public async IAsyncEnumerable<ExternalCalendarProviderDeltaPage> GetDeltaEventsAsync(
            string accessToken,
            string calendarId,
            string deltaToken,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            yield return new ExternalCalendarProviderDeltaPage([], deltaToken, true);
            await Task.CompletedTask;
        }
    }

    private sealed class TestLeaseService : IExternalCalendarSyncLeaseService
    {
        public Task<Guid?> TryAcquireAsync(Guid connectionId, CancellationToken cancellationToken = default)
            => Task.FromResult<Guid?>(Guid.NewGuid());

        public Task ReleaseAsync(Guid connectionId, Guid leaseId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
