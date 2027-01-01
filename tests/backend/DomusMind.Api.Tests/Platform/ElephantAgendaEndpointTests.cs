using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Modules.Lists;
using DomusMind.Modules.Lists.Persistence;
using System.Net;
using System.Net.Http.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Controllers;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

public sealed class ElephantAgendaEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly DateOnly Day = new(2027, 1, 18);
    private const string Path = "/api/agent/agenda/read";

    [Fact]
    public async Task Personal_agenda_reads_only_the_requesters_private_items()
    {
        await using var host = await StartAsync("UTC");
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
        var members = scope.ServiceProvider.GetRequiredService<IHouseholdReader>();
        var family = AgentApiHost.Household;
        foreach (var account in new[] { AgentApiHost.Alice, AgentApiHost.Brian })
        {
            var owner = await members.FindMemberByAccountAsync(family, account, default);
            var now = DateTime.UtcNow;
            var list = SharedList.Create(ListId.New(), FamilyId.From(family), ListName.Create("Personal"),
                ListKind.Create("general"), null, null, null, now, owner!.Id);
            list.SetPrivacy(true, false);
            var item = list.AddItem(ListItemId.New(), ListItemName.Create(owner.DisplayName + " surprise"), null, null, now);
            list.SetItemTemporal(item.Id, Day, null, null, now);
            db.SharedLists.Add(list);
        }
        await db.SaveChangesAsync();
        var claim = await ClaimAsync(host, "elephant");
        var shared = await ReadAsync(host, claim, "2027-01-18");
        (await shared.Content.ReadAsStringAsync()).Should().NotContain("surprise");
        var personal = await host.Client.SendAsync(host.WithBearer(HttpMethod.Get, Path + "?day=2027-01-18&mine=true", claim.WorkToken));
        (await personal.Content.ReadAsStringAsync()).Should().Contain("Alice surprise").And.NotContain("Brian surprise");
    }

    [Theory]
    [InlineData("owl")]
    [InlineData("elephant")]
    public async Task The_selected_agent_reads_the_day_including_member_routines_and_tasks(string agent)
    {
        await using var host = await StartAsync("America/New_York");
        var requested = agent == "owl" ? Day.AddDays(7) : Day;
        host.Clock!.SetUtcNow(new DateTimeOffset(requested.AddDays(1).ToDateTime(new TimeOnly(3, 0)), TimeSpan.Zero));
        var primary = await AddPlansAsync(host, requested);
        var claim = await ClaimAsync(host, agent);

        claim.AllowedTools.Should().Contain(ToolNames.ReadAgenda);
        claim.Item.Agent.Should().Be(agent);
        var response = await ReadAsync(host, claim, "today");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        var result = (await response.Content.ReadFromJsonAsync<AgendaReadToolResponse>())!;
        result.Day.Should().Be(requested);
        result.Plans.Should().ContainSingle().Which.Should().BeEquivalentTo(new AgendaPlanToolItem(primary, "Shared appointment", requested, null, null, null));
        result.Entries.Should().Contain(x => x.Kind == "routine" && x.Title == "Swimming" && x.People.SequenceEqual(new[] { "Brian" }));
        result.Entries.Where(x => x.Title == "Swimming").Select(x => x.Time)
            .Should().BeEquivalentTo(new TimeOnly?[] { new(9, 0), new(11, 0) });
        result.Entries.Should().Contain(x => x.Kind == "task" && x.Title == "Pack fruit" && x.Time == new TimeOnly(8, 15));
        result.Entries.Should().NotContain(x => x.Title == "Tuesday only");
        result.Truncated.Should().BeFalse();
    }

    [Theory]
    [InlineData("normal", "Alice appointment")]
    [InlineData("private", "Busy")]
    [InlineData(null, "Busy")]
    public async Task Calendars_include_owner_details_other_busy_time_and_all_provider_refresh_failures(string? sensitivity, string ownerTitle)
    {
        await using var host = await StartAsync("America/New_York");
        await using var scope = host.Services.CreateAsyncScope();
        var roster = (await scope.ServiceProvider.GetRequiredService<IHouseholdReader>()
            .GetMembersAsync(AgentApiHost.Household, default))!;
        var db = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
        await db.Set<ExternalCalendarEntry>().ExecuteDeleteAsync();
        await db.Set<ExternalCalendarFeed>().ExecuteDeleteAsync();
        await db.Set<ExternalCalendarConnection>().ExecuteDeleteAsync();
        var now = DateTime.UtcNow;
        foreach (var person in roster)
        foreach (var provider in new[] { ExternalCalendarProvider.Microsoft, ExternalCalendarProvider.Google })
        {
            if (person.AuthUserId == AgentApiHost.Operator && provider != ExternalCalendarProvider.Google) continue;
            var id = ExternalCalendarConnectionId.New();
            var connection = ExternalCalendarConnection.Connect(id, FamilyId.From(AgentApiHost.Household),
                MemberId.From(person.Id), provider, Guid.NewGuid().ToString(), "owner@example.test", null, null, now);
            connection.RecordSyncFailure("synthetic", "Synthetic failure", false, now);
            db.Set<ExternalCalendarConnection>().Add(connection);
            var feed = ExternalCalendarFeed.Create(id, "calendar", "Calendar", true, true, now);
            feed.SetHouseholdVisibility(person.AuthUserId == AgentApiHost.Brian, now);
            db.Set<ExternalCalendarFeed>().Add(feed);
            db.Set<ExternalCalendarEntry>().Add(new ExternalCalendarEntry
            {
                Id = Guid.NewGuid(), ConnectionId = id.Value, FeedId = feed.Id,
                Provider = ExternalCalendarProviderNames.ToProviderString(provider), ExternalEventId = "event",
                Title = provider == ExternalCalendarProvider.Google ? person.DisplayName + " Google appointment" : person.DisplayName + " appointment",
                Status = "confirmed", ProviderSensitivity = sensitivity,
                StartsAtUtc = Day.AddDays(1).ToDateTime(new TimeOnly(2, 0), DateTimeKind.Utc),
                EndsAtUtc = Day.AddDays(1).ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc),
                LastSeenAtUtc = now, CreatedAtUtc = now, UpdatedAtUtc = now
            });
        }
        await db.SaveChangesAsync();
        var claim = await ClaimAsync(host, "elephant");
        var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Get, Path + "?day=2027-01-18&mine=true", claim.WorkToken));
        var result = (await response.Content.ReadFromJsonAsync<AgendaReadToolResponse>())!;
        result.CalendarsNotUpdated.Should().BeEquivalentTo("Alice", "Brian");
        result.Entries.Should().Contain(x => x.Kind == "external-calendar-entry" && x.Title == ownerTitle && x.People.Contains("Alice") && x.Time == new TimeOnly(21, 0));
        result.Entries.Should().Contain(x => x.Kind == "external-calendar-entry" && x.Title == "Busy" && x.People.Contains("Brian"));
        result.Entries.Should().Contain(x => x.Title == (sensitivity == "normal" ? "Alice Google appointment" : "Busy") && x.People.Contains("Alice"));
        (await response.Content.ReadAsStringAsync()).Should().NotContain("Brian Google appointment").And.NotContain("Brian appointment");
        if (sensitivity != "normal")
            (await response.Content.ReadAsStringAsync()).Should().NotContain("Alice appointment");
        var shared = await ReadAsync(host, claim, "2027-01-18");
        var sharedData = (await shared.Content.ReadFromJsonAsync<AgendaReadToolResponse>())!;
        sharedData.Entries.Where(x => x.Kind == "external-calendar-entry").Should().HaveCount(2)
            .And.OnlyContain(x => x.Title == "Busy" && x.People.Contains("Brian"));
        sharedData.CalendarsNotUpdated.Should().Equal("Brian");

        await using var sqlConnection = new Npgsql.NpgsqlConnection(database.ConnectionString);
        await sqlConnection.OpenAsync();
        await using var hosted = new Npgsql.NpgsqlCommand("UPDATE platform.work_items SET routing='hosted_allowed' WHERE id=@id", sqlConnection);
        hosted.Parameters.AddWithValue("id", claim.Item.Id);
        await hosted.ExecuteNonQueryAsync();
        var excluded = await host.Client.SendAsync(host.WithBearer(HttpMethod.Get, Path + "?day=2027-01-18&mine=true", claim.WorkToken));
        var excludedData = (await excluded.Content.ReadFromJsonAsync<AgendaReadToolResponse>())!;
        excludedData.GoogleCalendarsExcluded.Should().BeTrue();
        excludedData.Entries.Should().NotContain(x => x.Title.Contains("Google"));
        excludedData.CalendarsNotUpdated.Should().NotContain("Oscar");

    }

    [Fact]
    public async Task Unauthorized_callers_and_out_of_contract_selectors_cannot_read_the_agenda()
    {
        await using var host = await StartAsync();
        (await host.Client.GetAsync(Path + "?day=today")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Carol,
            new { text = "Read the Agenda", agent = "elephant" }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var elephant = await ClaimAsync(host, "elephant");
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Get,
            $"{Path}?day=today&familyId={AgentApiHost.OtherHousehold}", elephant.WorkToken)))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Get, Path + "?day=today&day=tomorrow", elephant.WorkToken)))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Get, Path + "?day=today", AgentApiHost.Alice)))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await ReadAsync(host, elephant, "next Friday")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var relative = await ReadAsync(host, elephant, "today");
        relative.StatusCode.Should().Be(HttpStatusCode.OK);
        (await relative.Content.ReadFromJsonAsync<AgendaReadToolResponse>())!.Day.Should().BeNull("the fixture has no household time zone");
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"/api/agent-requests/{elephant.Item.Id}/cancel", AgentApiHost.Alice)))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ReadAsync(host, elephant, "2027-01-18")).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private Task<AgentApiHost> StartAsync(string? timeZone = null) => AgentApiHost.StartAsync(database,
        fakeClock: timeZone is not null,
        settings: new Dictionary<string, string?> { ["Tests:HouseholdTimeZone"] = timeZone, ["Tests:AgendaFixture"] = "true" },
        configureServices: services =>
        {
            services.AddScoped<ICalendarExternalEntryReader, CalendarExternalEntryReader>();
            services.AddControllers().AddApplicationPart(typeof(AgentAgendaController).Assembly);
        },
        configureApp: async app =>
        {
            app.MapControllers();
            await using var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options);
            await core.Database.MigrateAsync();
            await CalendarModule.MigrateCalendarAsync(app.Services, CancellationToken.None);
            await ListsModule.MigrateListsAsync(app.Services, CancellationToken.None);
        });

    private static async Task<Guid> AddPlansAsync(AgentApiHost host, DateOnly day)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var calendar = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
        var primary = Plan(AgentApiHost.Household, "Shared appointment", day);
        var cancelled = Plan(AgentApiHost.Household, "Cancelled appointment", day);
        cancelled.Cancel();
        calendar.CalendarEvents.AddRange(primary, cancelled,
            Plan(AgentApiHost.OtherHousehold, "Other household appointment", day),
            Plan(AgentApiHost.Household, "Tomorrow's appointment", day.AddDays(1)));
        await calendar.SaveChangesAsync();
        return primary.Id.Value;
    }

    private static CalendarEvent Plan(Guid family, string title, DateOnly day) => CalendarEvent.Create(
        CalendarEventId.New(), FamilyId.From(family), EventTitle.Create(title), "Internal description",
        EventTime.Day(day), HexColor.From("#3B82F6"), DateTime.UtcNow);

    private static async Task<ClaimWorkResponse> ClaimAsync(AgentApiHost host, string agent)
    {
        var request = host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Alice,
            new { text = "Read the Agenda", agent });
        (await host.Client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        return (await host.ClaimAsync())!;
    }

    private static Task<HttpResponseMessage> ReadAsync(AgentApiHost host, ClaimWorkResponse claim, string day) =>
        host.Client.SendAsync(host.WithBearer(HttpMethod.Get, $"{Path}?day={Uri.EscapeDataString(day)}", claim.WorkToken));
}
