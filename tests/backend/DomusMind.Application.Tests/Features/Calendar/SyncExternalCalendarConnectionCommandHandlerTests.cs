using DomusMind.Modules.Calendar.Integrations;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class SyncExternalCalendarConnectionCommandHandlerTests
{
    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private static CalendarDbContext CreateDb()
        => new(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static SyncExternalCalendarConnection.Handler BuildHandler(
        CalendarDbContext db,
        IExternalCalendarAuthService? authService = null,
        IExternalCalendarProviderClient? providerClient = null,
        IExternalCalendarSyncLeaseService? leaseService = null,
        StubCalendarAuthorizationService? authz = null) =>
        new(db,
            new StubCalendarEventLogWriter(),
            authz ?? new StubCalendarAuthorizationService(),
            new ConnectionOwnerTestReader(db),
            authService ?? new StubSyncAuthService("access-token"),
            providerClient ?? new StubSyncProviderClient(),
            leaseService ?? new StubSyncLeaseService(),
            NullLogger<SyncExternalCalendarConnection.Handler>.Instance);

    private static async Task<(CalendarDbContext Db, ExternalCalendarConnection Connection, Guid FamilyId, Guid MemberId)>
        SeedConnectionWithFeedsAsync(
            CalendarDbContext? db = null,
            params (string CalendarId, string Name, bool IsDefault, bool IsSelected)[] feeds)
    {
        db ??= CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        var connectionId = ExternalCalendarConnectionId.New();
        var now = DateTime.UtcNow;

        var connection = ExternalCalendarConnection.Connect(
            connectionId, familyId, memberId,
            ExternalCalendarProvider.Microsoft,
            "prov-account-id", "user@outlook.com", null, "common", now);

        db.Set<ExternalCalendarConnection>().Add(connection);
        db.SetExternalCalendarConnectionAuthMaterial(connection, "enc-token", "Calendars.Read");
        await db.SaveChangesAsync();
        connection.ClearDomainEvents();

        foreach (var (calendarId, name, isDefault, isSelected) in feeds)
        {
            var feed = ExternalCalendarFeed.Create(connectionId, calendarId, name, isDefault, isSelected, now);
            db.Set<ExternalCalendarFeed>().Add(feed);
        }

        if (feeds.Length > 0)
            await db.SaveChangesAsync();

        db.ChangeTracker.Clear();

        var loaded = await db.Set<ExternalCalendarConnection>()
            .Include(c => c.Feeds)
            .FirstAsync(c => c.Id == connectionId);

        return (db, loaded, familyId.Value, memberId.Value);
    }

    private static SyncExternalCalendarConnection.Command BuildCommand(
        Guid familyId, Guid memberId, Guid connectionId) =>
        new(familyId, memberId, connectionId, "manual", Guid.NewGuid());

    [Fact]
    public async Task InternalScheduledSyncRunsWithoutAnInteractiveOwnerButRequestReasonDoesNotGrantAuthority()
    {
        var (db, connection, family, member) = await SeedConnectionWithFeedsAsync();
        var authz = new StubCalendarAuthorizationService { CanAccess = false };
        var handler = BuildHandler(db, authz: authz);
        var manual = new SyncExternalCalendarConnection.Command(family, member, connection.Id.Value, "scheduled", Guid.NewGuid());
        Func<Task> denied = async () => await handler.Handle(manual, default);
        await denied.Should().ThrowAsync<CalendarException>();
        var forged = manual with { IsScheduled = true };
        Func<Task> forgedCall = async () => await handler.Handle(forged, default);
        await forgedCall.Should().ThrowAsync<CalendarException>();
        var scheduled = manual with { RequestedByUserId = Guid.Empty, IsScheduled = true };
        var wrongHousehold = scheduled with { FamilyId = Guid.NewGuid() };
        Func<Task> wrongHouseholdCall = async () => await handler.Handle(wrongHousehold, default);
        await wrongHouseholdCall.Should().ThrowAsync<CalendarException>();
        var result = await handler.Handle(scheduled, default);
        result.Should().NotBeNull();
    }

    // -----------------------------------------------------------------------
    // Tests
    // -----------------------------------------------------------------------

    [Theory]
    [InlineData(null, false, false, 1, 0)]
    [InlineData("   ", false, false, 1, 0)]
    [InlineData("unknownFutureValue", false, false, 1, 0)]
    [InlineData("normal", false, false, 0, 1)]
    [InlineData(null, true, false, 1, 0)]
    [InlineData(null, false, true, 1, 0)]
    public async Task ExistingUnknownPrivacyTriggersBoundedRecoveryWithoutDeletingEntries(
        string? sensitivity, bool fail, bool failAfterPage, int initialCalls, int deltaCalls)
    {
        var (db, connection, familyId, memberId) = await SeedConnectionWithFeedsAsync(
            feeds: [("cal-1", "Calendar", true, true)]);
        var feed = connection.Feeds.Single();
        var now = DateTime.UtcNow;
        feed.RecordDeltaToken("old-cursor", now);
        feed.RecordSyncWindow(now.AddDays(-1), now.AddDays(90), now);
        var entryId = Guid.NewGuid();
        db.Set<ExternalCalendarEntry>().Add(new ExternalCalendarEntry
        {
            Id = entryId, ConnectionId = connection.Id.Value, FeedId = feed.Id,
            Provider = "microsoft", ExternalEventId = "existing", Title = "Keep this event",
            Status = "confirmed", StartsAtUtc = now, ProviderSensitivity = sensitivity,
            CreatedAtUtc = now, UpdatedAtUtc = now, LastSeenAtUtc = now
        });
        await db.SaveChangesAsync();
        var provider = new StubSyncProviderClient(alwaysThrow: fail, failAfterPage: failAfterPage,
            returnRecoveredEvent: !fail && !failAfterPage && sensitivity != "normal");

        var result = await BuildHandler(db, providerClient: provider).Handle(
            BuildCommand(familyId, memberId, connection.Id.Value), CancellationToken.None);

        provider.InitialCalls.Should().Be(initialCalls);
        provider.DeltaCalls.Should().Be(deltaCalls);
        result.Status.Should().Be(fail || failAfterPage ? "failed" : "success");
        db.ChangeTracker.Clear();
        var entry = await db.Set<ExternalCalendarEntry>().SingleAsync(e => e.Id == entryId);
        entry.Title.Should().Be("Keep this event");
        entry.IsDeleted.Should().BeFalse();
        if (fail || failAfterPage)
            (await db.Set<ExternalCalendarFeed>().SingleAsync(f => f.Id == feed.Id)).LastDeltaToken.Should().Be("old-cursor");
    }

    [Fact]
    public async Task PrivacyRecoveryUpdatesExistingEntryWithoutReplacingItsIdentity()
    {
        var (db, connection, familyId, memberId) = await SeedConnectionWithFeedsAsync(
            feeds: [("cal-1", "Calendar", true, true)]);
        var feed = connection.Feeds.Single();
        var now = DateTime.UtcNow;
        feed.RecordDeltaToken("old-cursor", now);
        feed.RecordSyncWindow(now.AddDays(-1), now.AddDays(90), now);
        var entryId = Guid.NewGuid();
        db.Set<ExternalCalendarEntry>().Add(new ExternalCalendarEntry
        {
            Id = entryId, ConnectionId = connection.Id.Value, FeedId = feed.Id,
            Provider = "microsoft", ExternalEventId = "existing", Title = "Keep this event",
            Status = "confirmed", StartsAtUtc = now, CreatedAtUtc = now,
            UpdatedAtUtc = now, LastSeenAtUtc = now
        });
        await db.SaveChangesAsync();
        var provider = new StubSyncProviderClient(returnRecoveredEvent: true);

        await BuildHandler(db, providerClient: provider).Handle(
            BuildCommand(familyId, memberId, connection.Id.Value), CancellationToken.None);

        db.ChangeTracker.Clear();
        var entry = await db.Set<ExternalCalendarEntry>().SingleAsync();
        entry.Id.Should().Be(entryId);
        entry.Title.Should().Be("Keep this event");
        entry.ProviderSensitivity.Should().Be("normal");
        entry.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task CompletedRecoveryRetainsButStopsProjectingAnEntryAbsentFromTheProvider()
    {
        var (db, connection, familyId, memberId) = await SeedConnectionWithFeedsAsync(
            feeds: [("cal-1", "Calendar", true, true)]);
        var feed = connection.Feeds.Single();
        var now = DateTime.UtcNow;
        feed.RecordDeltaToken("old-cursor", now);
        feed.RecordSyncWindow(now.AddDays(-1), now.AddDays(90), now);
        var entryId = Guid.NewGuid();
        db.Set<ExternalCalendarEntry>().Add(new ExternalCalendarEntry
        {
            Id = entryId, ConnectionId = connection.Id.Value, FeedId = feed.Id,
            Provider = "microsoft", ExternalEventId = "missing", Title = "Retained original",
            Status = "confirmed", StartsAtUtc = now, SharingOverrideMode = "label", SharingOverrideLabel = "Work",
            CreatedAtUtc = now, UpdatedAtUtc = now, LastSeenAtUtc = now
        });
        var beforeWindow = Guid.NewGuid();
        var afterWindow = Guid.NewGuid();
        db.Set<ExternalCalendarEntry>().AddRange(new[]
        {
            new ExternalCalendarEntry
            {
                Id = beforeWindow, ConnectionId = connection.Id.Value, FeedId = feed.Id,
                Provider = "microsoft", ExternalEventId = "before", Title = "Older entry",
                Status = "confirmed", StartsAtUtc = now.AddDays(-3), CreatedAtUtc = now, UpdatedAtUtc = now, LastSeenAtUtc = now
            },
            new ExternalCalendarEntry
            {
                Id = afterWindow, ConnectionId = connection.Id.Value, FeedId = feed.Id,
                Provider = "microsoft", ExternalEventId = "after", Title = "Later entry",
                Status = "confirmed", StartsAtUtc = now.AddDays(366), CreatedAtUtc = now, UpdatedAtUtc = now, LastSeenAtUtc = now
            }
        });
        await db.SaveChangesAsync();

        var result = await BuildHandler(db, providerClient: new StubSyncProviderClient()).Handle(
            BuildCommand(familyId, memberId, connection.Id.Value), CancellationToken.None);

        result.Status.Should().Be("success");
        db.ChangeTracker.Clear();
        var entry = await db.Set<ExternalCalendarEntry>().SingleAsync(e => e.Id == entryId);
        entry.IsDeleted.Should().BeTrue();
        entry.Title.Should().Be("Retained original");
        entry.SharingOverrideLabel.Should().Be("Work");
        (await db.Set<ExternalCalendarEntry>().SingleAsync(e => e.Id == beforeWindow)).IsDeleted.Should().BeFalse();
        (await db.Set<ExternalCalendarEntry>().SingleAsync(e => e.Id == afterWindow)).IsDeleted.Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExpiredCursorReloadsWithoutApplyingAnIncompleteDeltaOrLosingSharing(bool failReload)
    {
        var (db, connection, familyId, memberId) = await SeedConnectionWithFeedsAsync(
            feeds: [("cal-1", "Calendar", true, true)]);
        var feed = connection.Feeds.Single();
        var now = DateTime.UtcNow;
        var oldWindowStart = now.AddDays(-2);
        var oldWindowEnd = now.AddDays(10);
        feed.RecordSyncWindow(oldWindowStart, oldWindowEnd, now);
        feed.RecordDeltaToken("old-cursor", now);
        feed.RecordSyncWindow(now.AddDays(-1), now.AddDays(90), now);
        var entryId = Guid.NewGuid();
        db.Set<ExternalCalendarEntry>().Add(new ExternalCalendarEntry
        {
            Id = entryId, ConnectionId = connection.Id.Value, FeedId = feed.Id,
            Provider = "microsoft", ExternalEventId = "existing", Title = "Keep this event",
            Status = "confirmed", StartsAtUtc = now, ProviderSensitivity = "normal",
            SharingOverrideMode = "label", SharingOverrideLabel = "Work",
            CreatedAtUtc = now, UpdatedAtUtc = now, LastSeenAtUtc = now
        });
        await db.SaveChangesAsync();
        var provider = new StubSyncProviderClient(deltaExpired: true, failReload: failReload, returnRecoveredEvent: true);

        var result = await BuildHandler(db, providerClient: provider).Handle(
            BuildCommand(familyId, memberId, connection.Id.Value), CancellationToken.None);

        provider.DeltaCalls.Should().Be(1);
        provider.InitialCalls.Should().Be(1);
        result.Status.Should().Be(failReload ? "failed" : "success");
        db.ChangeTracker.Clear();
        var entry = await db.Set<ExternalCalendarEntry>().SingleAsync();
        entry.Id.Should().Be(entryId);
        entry.IsDeleted.Should().BeFalse();
        entry.Title.Should().Be("Keep this event");
        entry.SharingOverrideMode.Should().Be("label");
        entry.SharingOverrideLabel.Should().Be("Work");
        var storedFeed = await db.Set<ExternalCalendarFeed>().SingleAsync(f => f.Id == feed.Id);
        storedFeed.LastDeltaToken.Should().Be(failReload ? "old-cursor" : "delta-token");
        if (failReload)
        {
            storedFeed.WindowStartUtc.Should().Be(oldWindowStart);
            storedFeed.WindowEndUtc.Should().Be(oldWindowEnd);
        }
    }

    [Fact]
    public async Task Handle_WhenAllFeedsFail_DoesNotMarkConnectionSuccessful()
    {
        var (db, connection, familyId, memberId) = await SeedConnectionWithFeedsAsync(
            feeds:
            [
                ("cal-1", "Work", true, true),
                ("cal-2", "Personal", false, true)
            ]);

        // Provider throws on every feed sync attempt.
        var providerClient = new StubSyncProviderClient(alwaysThrow: true);
        var handler = BuildHandler(db, providerClient: providerClient);

        var result = await handler.Handle(
            BuildCommand(familyId, memberId, connection.Id.Value),
            CancellationToken.None);

        result.SyncedFeedCount.Should().Be(0);
        result.Status.Should().Be("failed");

        db.ChangeTracker.Clear();
        var updated = await db.Set<ExternalCalendarConnection>()
            .FirstAsync(c => c.Id == connection.Id);

        updated.Status.Should().Be(ExternalCalendarConnectionStatus.Failed);
        updated.LastSuccessfulSyncUtc.Should().BeNull("no feeds synced successfully");
        updated.LastErrorCode.Should().Be("sync_all_feeds_failed");
        updated.LastSyncAttemptUtc.Should().NotBeNull();
        updated.LastSyncFailureUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WhenOneOfTwoFeedsFails_MarksConnectionPartialFailure()
    {
        var (db, connection, familyId, memberId) = await SeedConnectionWithFeedsAsync(
            feeds:
            [
                ("cal-1", "Work", true, true),
                ("cal-2", "Personal", false, true)
            ]);

        // Provider throws only for cal-2.
        var providerClient = new StubSyncProviderClient(throwForCalendarId: "cal-2");
        var handler = BuildHandler(db, providerClient: providerClient);

        var result = await handler.Handle(
            BuildCommand(familyId, memberId, connection.Id.Value),
            CancellationToken.None);

        result.SyncedFeedCount.Should().Be(1);
        result.Status.Should().Be("partial_failure");

        db.ChangeTracker.Clear();
        var updated = await db.Set<ExternalCalendarConnection>()
            .FirstAsync(c => c.Id == connection.Id);

        updated.Status.Should().Be(ExternalCalendarConnectionStatus.PartialFailure);
        updated.LastSuccessfulSyncUtc.Should().NotBeNull("at least one feed synced");
        updated.LastSyncFailureUtc.Should().NotBeNull("one or more feeds failed");
        updated.LastErrorCode.Should().Be("sync_partial_failure");
    }

    [Fact]
    public async Task Handle_WhenNoSelectedFeeds_MarksConnectionSuccessful()
    {
        // No selected feeds → 0 selected, 0 failed → should still be healthy
        // (nothing to sync is not a failure).
        var (db, connection, familyId, memberId) = await SeedConnectionWithFeedsAsync(
            feeds: [("cal-1", "Work", true, false)]);  // unselected

        var handler = BuildHandler(db);

        var result = await handler.Handle(
            BuildCommand(familyId, memberId, connection.Id.Value),
            CancellationToken.None);

        result.SyncedFeedCount.Should().Be(0);
        result.Status.Should().Be("success");
    }

    [Fact]
    public async Task Handle_WhenSelectedFeedSyncSucceeds_StatusBecomesSuccess()
    {
        var (db, connection, familyId, memberId) = await SeedConnectionWithFeedsAsync(
            feeds: [("cal-1", "Work", true, true)]);

        var handler = BuildHandler(db);

        var result = await handler.Handle(
            BuildCommand(familyId, memberId, connection.Id.Value),
            CancellationToken.None);

        result.SyncedFeedCount.Should().Be(1);
        result.Status.Should().Be("success");

        db.ChangeTracker.Clear();
        var updated = await db.Set<ExternalCalendarConnection>()
            .FirstAsync(c => c.Id == connection.Id);

        updated.Status.Should().Be(ExternalCalendarConnectionStatus.Healthy);
        updated.LastSuccessfulSyncUtc.Should().NotBeNull();
        updated.LastSyncFailureUtc.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenUnexpectedExceptionOccurs_SyncingStateDoesNotPersist()
    {
        var (db, connection, familyId, memberId) = await SeedConnectionWithFeedsAsync(
            feeds: [("cal-1", "Work", true, true)]);

        var throwingAuthService = new ThrowingSyncAuthService();
        var handler = BuildHandler(db, authService: throwingAuthService);

        var act = () => handler.Handle(
            BuildCommand(familyId, memberId, connection.Id.Value),
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();

        db.ChangeTracker.Clear();
        var updated = await db.Set<ExternalCalendarConnection>()
            .FirstAsync(c => c.Id == connection.Id);

        updated.Status.Should().Be(ExternalCalendarConnectionStatus.Failed);
        updated.Status.Should().NotBe(ExternalCalendarConnectionStatus.Syncing);
        updated.LastSyncAttemptUtc.Should().NotBeNull();
        updated.LastSyncFailureUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WhenUnexpectedExceptionOccurs_AlwaysReleasesLease()
    {
        var (db, connection, familyId, memberId) = await SeedConnectionWithFeedsAsync(
            feeds: [("cal-1", "Work", true, true)]);

        var lease = new TrackingSyncLeaseService();
        var handler = BuildHandler(
            db,
            authService: new ThrowingSyncAuthService(),
            leaseService: lease);

        var act = () => handler.Handle(
            BuildCommand(familyId, memberId, connection.Id.Value),
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        lease.Released.Should().BeTrue();
        lease.ReleasedConnectionId.Should().Be(connection.Id.Value);
    }

    // -----------------------------------------------------------------------
    // Stubs
    // -----------------------------------------------------------------------

    private sealed class StubSyncAuthService : IExternalCalendarAuthService
    {
        private readonly string? _token;

        public StubSyncAuthService(string? token) => _token = token;

        public Task<string?> CreateAuthorizationUrlAsync(Guid familyId, Guid memberId, Guid requestedByUserId, string redirectUri, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(null);

        public Task<ExternalCalendarProviderAccount> ExchangeAuthorizationCodeAsync(
            string authorizationCode, string state, Guid familyId, Guid memberId, Guid requestedByUserId, string redirectUri, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<string?> GetAccessTokenAsync(Guid connectionId, CancellationToken cancellationToken = default)
            => Task.FromResult(_token);

        public Task RevokeAsync(Guid connectionId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class ThrowingSyncAuthService : IExternalCalendarAuthService
    {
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
            => throw new InvalidOperationException("Simulated token acquisition failure.");

        public Task RevokeAsync(Guid connectionId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class StubSyncProviderClient : IExternalCalendarProviderClient
    {
        public int InitialCalls { get; private set; }
        public int DeltaCalls { get; private set; }
        private readonly bool _alwaysThrow;
        private readonly bool _failAfterPage;
        private readonly bool _returnRecoveredEvent;
        private readonly bool _deltaExpired;
        private readonly bool _failReload;
        private readonly string? _throwForCalendarId;

        public StubSyncProviderClient(bool alwaysThrow = false, string? throwForCalendarId = null, bool failAfterPage = false, bool returnRecoveredEvent = false, bool deltaExpired = false, bool failReload = false)
        {
            _alwaysThrow = alwaysThrow;
            _failAfterPage = failAfterPage;
            _returnRecoveredEvent = returnRecoveredEvent;
            _deltaExpired = deltaExpired;
            _failReload = failReload;
            _throwForCalendarId = throwForCalendarId;
        }

        public Task<IReadOnlyCollection<ExternalCalendarProviderCalendar>> GetCalendarsAsync(
            string accessToken, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<ExternalCalendarProviderCalendar>>([]);

        public async IAsyncEnumerable<ExternalCalendarProviderDeltaPage> GetInitialEventsAsync(
            string accessToken, string calendarId, DateTime windowStartUtc, DateTime windowEndUtc,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            InitialCalls++;
            if (_alwaysThrow || _failReload || calendarId == _throwForCalendarId)
                throw new InvalidOperationException($"Simulated feed sync failure for {calendarId}.");

            if (_failAfterPage)
            {
                yield return new ExternalCalendarProviderDeltaPage(
                    [new ExternalCalendarProviderEvent("existing", null, null, "", DateTime.UtcNow,
                        null, false, null, null, "cancelled", null, null, true)], null, false);
                throw new InvalidOperationException("Provider failed after the first page.");
            }
            if (_returnRecoveredEvent)
            {
                yield return new ExternalCalendarProviderDeltaPage(
                    [new ExternalCalendarProviderEvent("existing", null, null, "Keep this event", DateTime.UtcNow,
                        null, false, null, null, "confirmed", null, null, false, Sensitivity: "normal")], "delta-token", true);
                yield break;
            }
            yield return new ExternalCalendarProviderDeltaPage([], "delta-token", true);
            await Task.CompletedTask;
        }

        public async IAsyncEnumerable<ExternalCalendarProviderDeltaPage> GetDeltaEventsAsync(
            string accessToken, string calendarId, string deltaToken,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            DeltaCalls++;
            if (_deltaExpired)
            {
                yield return new ExternalCalendarProviderDeltaPage(
                    [new ExternalCalendarProviderEvent("existing", null, null, "", DateTime.UtcNow,
                        null, false, null, null, "cancelled", null, null, true)], null, false);
                throw new HttpRequestException("Cursor expired", null, System.Net.HttpStatusCode.Gone);
            }
            if (_alwaysThrow || calendarId == _throwForCalendarId)
                throw new InvalidOperationException($"Simulated feed sync failure for {calendarId}.");

            yield return new ExternalCalendarProviderDeltaPage([], deltaToken, true);
            await Task.CompletedTask;
        }
    }

    private sealed class StubSyncLeaseService : IExternalCalendarSyncLeaseService
    {
        public Task<Guid?> TryAcquireAsync(Guid connectionId, CancellationToken cancellationToken = default)
            => Task.FromResult<Guid?>(Guid.NewGuid());

        public Task ReleaseAsync(Guid connectionId, Guid leaseId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class TrackingSyncLeaseService : IExternalCalendarSyncLeaseService
    {
        private readonly Guid _leaseId = Guid.NewGuid();

        public bool Released { get; private set; }
        public Guid? ReleasedConnectionId { get; private set; }

        public Task<Guid?> TryAcquireAsync(Guid connectionId, CancellationToken cancellationToken = default)
            => Task.FromResult<Guid?>(_leaseId);

        public Task ReleaseAsync(Guid connectionId, Guid leaseId, CancellationToken cancellationToken = default)
        {
            if (leaseId == _leaseId)
            {
                Released = true;
                ReleasedConnectionId = connectionId;
            }

            return Task.CompletedTask;
        }
    }
}
