using System.Net;
using DomusMind.Api.Controllers;
using DomusMind.Api.Tests.Platform;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Integrations;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Family.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Calendar;

public sealed class CalendarSharingApiTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task ConnectionStatusIsAvailableToManagersWithoutAccountDetails()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureServices: services =>
            {
                services.AddScoped<IFamilyAuthorizationService, TestFamilyAuthorization>();
                services.AddScoped<IQueryHandler<GetMemberExternalCalendarConnections.Query, IReadOnlyCollection<ExternalCalendarConnectionSummaryResponse>>, GetMemberExternalCalendarConnections.Handler>();
                services.AddScoped<IQueryHandler<GetHouseholdCalendarConnectionStatuses.Query, IReadOnlyList<HouseholdCalendarConnectionStatusResponse>>, GetHouseholdCalendarConnectionStatuses.Handler>();
            },
            configureApp: app => { app.MapCalendarEndpoints(); return Task.CompletedTask; });
        var owner = (await host.Services.GetRequiredService<IHouseholdReader>().FindMemberByAccountAsync(
            AgentApiHost.Household, AgentApiHost.Brian, CancellationToken.None))!;
        await using (var core = new DomusMindDbContext(new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options))
            await core.Database.MigrateAsync();
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
            await db.Database.MigrateAsync();
            db.Set<ExternalCalendarConnection>().Add(ExternalCalendarConnection.Connect(ExternalCalendarConnectionId.New(),
                FamilyId.From(AgentApiHost.Household), MemberId.From(owner.Id), ExternalCalendarProvider.Microsoft,
                "private-account", "secret@example.test", "Private account", null, DateTime.UtcNow));
            await db.SaveChangesAsync();
        }
        var list = $"/api/families/{AgentApiHost.Household}/members/{owner.Id}/external-calendar-connections";
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Get, list, AgentApiHost.Alice))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var ownerResponse = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, list, AgentApiHost.Brian));
        ownerResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ownerResponse.Content.ReadAsStringAsync()).Should().Contain("secret@example.test");
        var statuses = $"/api/families/{AgentApiHost.Household}/external-calendar-statuses";
        var managerResponse = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, statuses, AgentApiHost.Alice));
        managerResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await managerResponse.Content.ReadAsStringAsync();
        body.Should().Contain(owner.Id.ToString()).And.NotContain("secret").And.NotContain("account");
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Get, statuses, AgentApiHost.Brian))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Get, statuses, AgentApiHost.Carol))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task OnlyTheCalendarOwnerCanReadOrChangeSharingChoices()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureServices: services =>
            {
                services.AddControllers().AddApplicationPart(typeof(CalendarSharingController).Assembly);
                services.AddScoped<IFamilyAuthorizationService, TestFamilyAuthorization>();
                services.AddScoped<ICalendarSharing, CalendarSharing>();
                services.AddScoped<ICommandHandler<SetCalendarFeedSharing.Command, bool>, SetCalendarFeedSharing.Handler>();
                services.AddScoped<ICommandHandler<SetCalendarEntrySharing.Command, bool>, SetCalendarEntrySharing.Handler>();
                services.AddScoped<IQueryHandler<GetCalendarEntrySharing.Query, CalendarEntrySharingResponse>, GetCalendarEntrySharing.Handler>();
            },
            configureApp: app => { app.MapControllers(); return Task.CompletedTask; });
        var owner = (await host.Services.GetRequiredService<IHouseholdReader>().FindMemberByAccountAsync(
            AgentApiHost.Household, AgentApiHost.Alice, CancellationToken.None))!;
        await using (var core = new DomusMindDbContext(
            new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options))
            await core.Database.MigrateAsync();
        var now = DateTime.UtcNow;
        var connectionId = ExternalCalendarConnectionId.New();
        var feed = ExternalCalendarFeed.Create(connectionId, "calendar", "Calendar", true, true, now);
        var entryId = Guid.NewGuid();
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
            await db.Database.MigrateAsync();
            db.Set<ExternalCalendarConnection>().Add(ExternalCalendarConnection.Connect(connectionId,
                FamilyId.From(AgentApiHost.Household), MemberId.From(owner.Id), ExternalCalendarProvider.Microsoft,
                "account", "owner@example.test", null, null, now));
            db.Set<ExternalCalendarFeed>().Add(feed);
            db.Set<ExternalCalendarEntry>().Add(new ExternalCalendarEntry
            {
                Id = entryId, ConnectionId = connectionId.Value, FeedId = feed.Id, Provider = "microsoft",
                ExternalEventId = "provider-id", Title = "Original title", StartsAtUtc = now,
                Status = "confirmed", ProviderSensitivity = "normal", CreatedAtUtc = now, UpdatedAtUtc = now, LastSeenAtUtc = now
            });
            await db.SaveChangesAsync();
        }
        var root = $"/api/families/{AgentApiHost.Household}/members/{owner.Id}";
        var feedUrl = $"{root}/external-calendar-connections/{connectionId.Value}/feeds/{feed.Id}/sharing";
        var entryUrl = $"{root}/external-calendar-connections/{connectionId.Value}/entries/{entryId}/sharing";
        var readUrl = $"{root}/external-calendar-entries/{entryId}/sharing";
        using var anonymous = new HttpRequestMessage(HttpMethod.Put, feedUrl) { Content = System.Net.Http.Json.JsonContent.Create(new CalendarSharingRequest("label", "Work")) };
        (await host.Client.SendAsync(anonymous)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Put, feedUrl, AgentApiHost.Brian, new CalendarSharingRequest("label", "Work")))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Get, readUrl, AgentApiHost.Brian))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Put, feedUrl, AgentApiHost.Alice, new CalendarSharingRequest("label", "Work")))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Put, entryUrl, AgentApiHost.Alice, new CalendarSharingRequest("full", null)))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, readUrl, AgentApiHost.Alice));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Contain("full").And.NotContain("Original title");
    }

    [Fact]
    public async Task UnknownPrivacyRecoveryRunsAgainstPostgresAndPreservesAnEventOverride()
    {
        var provider = new RecoveryProvider();
        await using var host = await AgentApiHost.StartAsync(database,
            configureServices: services =>
            {
                services.AddScoped<IFamilyAuthorizationService, TestFamilyAuthorization>();
                services.AddScoped<IEventLogWriter, NoopEventLog>();
                services.AddSingleton<IExternalCalendarProviderClient>(provider);
                services.AddScoped<IExternalCalendarAuthService, RecoveryAuth>();
                services.AddScoped<IExternalCalendarSyncLeaseService, RecoveryLease>();
                services.AddScoped<ICommandHandler<SyncExternalCalendarConnection.Command, SyncExternalCalendarConnectionResponse>, SyncExternalCalendarConnection.Handler>();
            },
            configureApp: app => { app.MapCalendarEndpoints(); return Task.CompletedTask; });
        var owner = (await host.Services.GetRequiredService<IHouseholdReader>().FindMemberByAccountAsync(
            AgentApiHost.Household, AgentApiHost.Alice, CancellationToken.None))!;
        await using (var core = new DomusMindDbContext(
            new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options))
            await core.Database.MigrateAsync();
        var now = DateTime.UtcNow;
        var connectionId = ExternalCalendarConnectionId.New();
        var feed = ExternalCalendarFeed.Create(connectionId, "calendar", "Calendar", true, true, now);
        feed.RecordDeltaToken("old-cursor", now);
        var entryId = Guid.NewGuid();
        var missingId = Guid.NewGuid();
        var outsideId = Guid.NewGuid();
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
            await db.Database.MigrateAsync();
            db.Set<ExternalCalendarConnection>().Add(ExternalCalendarConnection.Connect(connectionId,
                FamilyId.From(AgentApiHost.Household), MemberId.From(owner.Id), ExternalCalendarProvider.Microsoft,
                "account", "owner@example.test", null, null, now));
            db.Set<ExternalCalendarFeed>().Add(feed);
            db.Set<ExternalCalendarEntry>().Add(new ExternalCalendarEntry
            {
                Id = entryId, ConnectionId = connectionId.Value, FeedId = feed.Id, Provider = "microsoft",
                ExternalEventId = "provider-id", Title = "Original title", StartsAtUtc = now,
                Status = "confirmed", ProviderSensitivity = "unknownFutureValue", SharingOverrideMode = "label",
                SharingOverrideLabel = "Work", CreatedAtUtc = now, UpdatedAtUtc = now, LastSeenAtUtc = now
            });
            db.Set<ExternalCalendarEntry>().AddRange(new[]
            {
                new ExternalCalendarEntry
                {
                    Id = missingId, ConnectionId = connectionId.Value, FeedId = feed.Id, Provider = "microsoft",
                    ExternalEventId = "missing-id", Title = "Retained missing event", StartsAtUtc = now,
                    Status = "confirmed", ProviderSensitivity = "normal", SharingOverrideMode = "label",
                    SharingOverrideLabel = "Work", CreatedAtUtc = now, UpdatedAtUtc = now, LastSeenAtUtc = now
                },
                new ExternalCalendarEntry
                {
                    Id = outsideId, ConnectionId = connectionId.Value, FeedId = feed.Id, Provider = "microsoft",
                    ExternalEventId = "outside-id", Title = "Outside the sync window", StartsAtUtc = now.AddDays(366),
                    Status = "confirmed", ProviderSensitivity = "normal", CreatedAtUtc = now, UpdatedAtUtc = now, LastSeenAtUtc = now
                }
            });
            await db.SaveChangesAsync();
        }
        var url = $"/api/families/{AgentApiHost.Household}/members/{owner.Id}/external-calendar-connections/{connectionId.Value}/sync";
        var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, url, AgentApiHost.Alice, new { reason = "manual" }));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        provider.InitialCalls.Should().Be(1);
        using var checkScope = host.Services.CreateScope();
        var stored = await checkScope.ServiceProvider.GetRequiredService<CalendarDbContext>()
            .Set<ExternalCalendarEntry>().SingleAsync(e => e.Id == entryId);
        stored.ProviderSensitivity.Should().Be("normal");
        stored.SharingOverrideLabel.Should().Be("Work");
        stored.Title.Should().Be("Original title");
        var missing = await checkScope.ServiceProvider.GetRequiredService<CalendarDbContext>()
            .Set<ExternalCalendarEntry>().SingleAsync(e => e.Id == missingId);
        missing.IsDeleted.Should().BeTrue();
        missing.Title.Should().Be("Retained missing event");
        missing.SharingOverrideLabel.Should().Be("Work");
        var outside = await checkScope.ServiceProvider.GetRequiredService<CalendarDbContext>()
            .Set<ExternalCalendarEntry>().SingleAsync(e => e.Id == outsideId);
        outside.IsDeleted.Should().BeFalse();
        var reader = new CalendarExternalEntryReader(checkScope.ServiceProvider.GetRequiredService<CalendarDbContext>());
        var today = DateOnly.FromDateTime(now);
        var visible = await reader.GetEntriesAsync([owner.Id], today.AddDays(-3), today.AddDays(370), CancellationToken.None);
        visible.Should().ContainSingle().Which.Title.Should().Be("Work");
    }

    private sealed class NoopEventLog : IEventLogWriter
    {
        public Task WriteAsync(IReadOnlyCollection<IAggregateRoot> aggregates, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class RecoveryAuth : IExternalCalendarAuthService
    {
        public Task<string?> CreateAuthorizationUrlAsync(Guid familyId, Guid memberId, Guid userId, string redirectUri, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
        public Task<ExternalCalendarProviderAccount> ExchangeAuthorizationCodeAsync(string code, string state, Guid familyId, Guid memberId, Guid userId, string redirectUri, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<string?> GetAccessTokenAsync(Guid connectionId, CancellationToken cancellationToken = default) => Task.FromResult<string?>("synthetic-token");
        public Task RevokeAsync(Guid connectionId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class RecoveryLease : IExternalCalendarSyncLeaseService
    {
        public Task<Guid?> TryAcquireAsync(Guid connectionId, CancellationToken cancellationToken = default) => Task.FromResult<Guid?>(Guid.NewGuid());
        public Task ReleaseAsync(Guid connectionId, Guid leaseId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class RecoveryProvider : IExternalCalendarProviderClient
    {
        public int InitialCalls { get; private set; }
        public Task<IReadOnlyCollection<ExternalCalendarProviderCalendar>> GetCalendarsAsync(string token, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyCollection<ExternalCalendarProviderCalendar>>([]);
        public async IAsyncEnumerable<ExternalCalendarProviderDeltaPage> GetInitialEventsAsync(string token, string calendarId, DateTime start, DateTime end,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            InitialCalls++;
            yield return new ExternalCalendarProviderDeltaPage(
                [new ExternalCalendarProviderEvent("provider-id", null, null, "Original title", DateTime.UtcNow,
                    null, false, null, null, "confirmed", null, null, false, Sensitivity: "normal")], "new-cursor", true);
            await Task.CompletedTask;
        }
        public IAsyncEnumerable<ExternalCalendarProviderDeltaPage> GetDeltaEventsAsync(string token, string calendarId, string cursor, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Unknown privacy must trigger recovery.");
    }

    private sealed class TestFamilyAuthorization : IFamilyAuthorizationService
    {
        public Task<bool> CanAccessFamilyAsync(Guid userId, Guid familyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(familyId == AgentApiHost.Household && (userId == AgentApiHost.Alice || userId == AgentApiHost.Brian));
    }
}
