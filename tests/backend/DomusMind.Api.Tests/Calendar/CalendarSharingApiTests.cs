using System.Net;
using DomusMind.Api.Controllers;
using DomusMind.Api.Tests.Platform;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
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

    private sealed class TestFamilyAuthorization : IFamilyAuthorizationService
    {
        public Task<bool> CanAccessFamilyAsync(Guid userId, Guid familyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(familyId == AgentApiHost.Household && (userId == AgentApiHost.Alice || userId == AgentApiHost.Brian));
    }
}
