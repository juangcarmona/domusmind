using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Calendar.Behaviours;

/// <summary>Private calendar subscriptions and dated notes, through the API of the composed application, on PostgreSQL.</summary>
[Collection(ComposedAppCollection.Name)]
public sealed class SubscriptionAndNoteBehaviours(ComposedApp app)
{
    private const string Subscriptions = "/api/calendar/subscriptions";

    [Fact]
    public async Task A_subscription_gives_its_owner_a_private_link_for_twelve_months()
    {
        var home = await Household.CreateAsync(app);
        var before = DateTime.UtcNow;

        var created = await CreateAsync(home, home.Adult, "  Phone ");

        created.Label.Should().Be("Phone");
        created.ExpiresAtUtc.Should().BeCloseTo(before.AddMonths(12), TimeSpan.FromMinutes(1));
        var token = Token(created);
        token.Length.Should().BeGreaterThan(20);
        var own = (await ListAsync(home, home.Adult)).Should().ContainSingle().Subject;
        (own.Id, own.Label, own.MemberId, own.RevokedAtUtc, own.LastAccessedAtUtc, own.AccessCount).Should().Be((created.Id, "Phone", null, null, null, 0));
        (await home.Adult.Client.GetStringAsync($"{Subscriptions}?familyId={home.Id}")).Should().NotContain(token, "the link is shown only once");
        (await StoredAsync(created.Id)).Should().NotContain(token);
        (await ListAsync(home, home.Manager)).Should().BeEmpty("each person sees only their own");
    }

    [Fact]
    public async Task A_subscription_needs_a_label_and_a_person_of_the_household()
    {
        var home = await Household.CreateAsync(app);
        var other = await Household.CreateAsync(app);

        await IsAsync(SendAsync(home, home.Manager, " "), HttpStatusCode.BadRequest);
        await IsAsync(SendAsync(home, home.Manager, new string('a', 101)), HttpStatusCode.BadRequest);
        await IsAsync(SendAsync(home, home.Manager, "Phone", other.Adult.MemberId), HttpStatusCode.BadRequest);
        await IsAsync(SendAsync(home, other.Manager, "Phone"), HttpStatusCode.Forbidden);
        await IsAsync(other.Manager.Client.GetAsync($"{Subscriptions}?familyId={home.Id}"), HttpStatusCode.Forbidden);

        (await ListAsync(home, home.Manager)).Should().BeEmpty();
    }

    [Fact]
    public async Task The_feed_has_only_the_title_and_the_time_of_the_Plans_in_its_scope()
    {
        var home = await Household.CreateAsync(app);
        await PlanAsync(home, home.PlanFor(home.Child.MemberId) with { Title = "Football", Description = "Secret description" });
        await PlanAsync(home, home.PlanFor() with { Title = "Family lunch", Time = null, EndDate = "2027-03-11" });
        await PlanAsync(await Household.CreateAsync(app), null, "Neighbours party");
        var imported = await home.ImportAsync(home.Child);
        var everything = await CreateAsync(home, home.Manager, "Everything");
        var child = await CreateAsync(home, home.Manager, "One person", home.Child.MemberId);

        var household = await FeedAsync(everything);
        var single = await FeedAsync(child);

        household.Should().Contain("SUMMARY:Football").And.Contain("DTSTART:20270310T170000")
            .And.Contain("SUMMARY:Family lunch").And.Contain("DTSTART;VALUE=DATE:20270310").And.Contain("DTEND;VALUE=DATE:20270312");
        single.Should().Contain("SUMMARY:Football").And.NotContain("Family lunch");
        foreach (var feed in new[] { household, single })
            feed.Should().NotContainAny("Neighbours party", imported.Title, imported.AccountEmail, "Secret description", "Juanito", home.Child.MemberId.ToString());
        var used = (await ListAsync(home, home.Manager)).Single(item => item.Id == everything.Id);
        used.AccessCount.Should().Be(1);
        used.LastAccessedAtUtc.Should().NotBeNull();
        (await home.Manager.Client.GetFromJsonAsync<FamilyTimelineResponse>($"/api/events?familyId={home.Id}"))!.Events.Should().HaveCount(2);
    }

    [Fact]
    public async Task A_revoked_expired_or_unknown_link_gives_nothing()
    {
        var home = await Household.CreateAsync(app);
        await PlanAsync(home, home.PlanFor());
        var revoked = await CreateAsync(home, home.Adult, "Old phone");
        var expired = await CreateAsync(home, home.Adult, "Older phone");

        await IsAsync(home.Manager.Client.DeleteAsync($"{Subscriptions}/{revoked.Id}"), HttpStatusCode.NotFound);
        (await FeedAsync(revoked)).Should().Contain("Dentist", "only its owner can revoke it");
        await IsAsync(home.Adult.Client.DeleteAsync($"{Subscriptions}/{revoked.Id}"), HttpStatusCode.NoContent);
        await ExecuteAsync($"UPDATE calendar.calendar_subscriptions SET expires_at_utc = now() - interval '1 minute' WHERE id = '{expired.Id}'");

        foreach (var token in new[] { Token(revoked), Token(expired), new string('x', 43) })
            await IsAsync(app.CreateClient().GetAsync($"/calendar/subscriptions/{token}.ics"), HttpStatusCode.NotFound);
        (await ListAsync(home, home.Adult)).Single(item => item.Id == revoked.Id).RevokedAtUtc.Should().NotBeNull();
        (await home.Manager.Client.GetFromJsonAsync<FamilyTimelineResponse>($"/api/events?familyId={home.Id}"))!.Events.Should().ContainSingle();
    }

    [Fact]
    public async Task The_link_of_somebody_without_access_gives_nothing()
    {
        var home = await Household.CreateAsync(app);
        await PlanAsync(home, home.PlanFor());
        var (theirs, mine) = (await CreateAsync(home, home.Adult, "Phone"), await CreateAsync(home, home.Manager, "Phone"));
        (await FeedAsync(theirs)).Should().Contain("Dentist");

        await IsAsync(home.Manager.Client.PostAsync($"/api/families/{home.Id}/members/{home.Adult.MemberId}/disable-access", null), HttpStatusCode.OK);

        await IsAsync(app.CreateClient().GetAsync($"/calendar/subscriptions/{Token(theirs)}.ics"), HttpStatusCode.NotFound);
        (await FeedAsync(mine)).Should().Contain("Dentist");
    }

    [Fact]
    public async Task A_dated_note_appears_on_its_day_and_changes_no_Plan()
    {
        var home = await Household.CreateAsync(app);
        await PlanAsync(home, home.PlanFor());
        var plans = (await TimelineAsync(home, "2027-03-10")).Events;

        await IsAsync(NoteAsync(home, home.Child, "  Vera lost her first tooth "), HttpStatusCode.Created);

        var day = await TimelineAsync(home, "2027-03-10");
        day.Notes.Should().ContainSingle().Which.Text.Should().Be("Vera lost her first tooth");
        day.Events.Should().BeEquivalentTo(plans);
        (await TimelineAsync(home, "2027-03-11")).Notes.Should().BeEmpty();
        await IsAsync(NoteAsync(home, home.Child, " "), HttpStatusCode.BadRequest);
        await IsAsync(NoteAsync(home, (await Household.CreateAsync(app)).Manager, "Not mine"), HttpStatusCode.Forbidden);
        (await TimelineAsync(home, "2027-03-10")).Notes.Should().ContainSingle();
    }

    private static Task<HttpResponseMessage> NoteAsync(Household home, Person by, string text) =>
        by.Client.PostAsJsonAsync("/api/events/timeline-notes", new AddTimelineNoteRequest(home.Id, text, Household.Day));

    private static async Task<FamilyTimelineResponse> TimelineAsync(Household home, string day) =>
        (await home.Manager.Client.GetFromJsonAsync<FamilyTimelineResponse>($"/api/events?familyId={home.Id}&from={day}&to={day}"))!;

    private static Task<HttpResponseMessage> SendAsync(Household home, Person by, string label, Guid? person = null) =>
        by.Client.PostAsJsonAsync(Subscriptions, new CreateCalendarSubscriptionRequest(home.Id, label, person));

    private static async Task<CreateCalendarSubscriptionResponse> CreateAsync(Household home, Person by, string label, Guid? person = null)
    {
        using var response = await SendAsync(home, by, label, person);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<CreateCalendarSubscriptionResponse>())!;
    }

    private static async Task<CalendarSubscriptionSummary[]> ListAsync(Household home, Person by) =>
        (await by.Client.GetFromJsonAsync<CalendarSubscriptionSummary[]>($"{Subscriptions}?familyId={home.Id}"))!;

    private static string Token(CreateCalendarSubscriptionResponse created) => Path.GetFileNameWithoutExtension(new Uri(created.Url).AbsolutePath);

    /// <summary>What an external calendar client receives. It has only the link and no session.</summary>
    private Task<string> FeedAsync(CreateCalendarSubscriptionResponse created) => app.CreateClient().GetStringAsync(new Uri(created.Url).AbsolutePath);

    private static Task PlanAsync(Household home, ScheduleEventRequest? plan, string title = "Dentist") =>
        IsAsync(home.Manager.Client.PostAsJsonAsync("/api/events", plan ?? home.PlanFor() with { Title = title }), HttpStatusCode.Created);

    private async Task<string> StoredAsync(Guid id)
    {
        using var scope = app.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<CalendarDbContext>().Database
            .SqlQuery<string>($"SELECT row_to_json(s)::text AS \"Value\" FROM calendar.calendar_subscriptions s WHERE id = {id}").SingleAsync();
    }

    private async Task ExecuteAsync(string sql)
    {
        using var scope = app.Services.CreateScope();
        (await scope.ServiceProvider.GetRequiredService<CalendarDbContext>().Database.ExecuteSqlRawAsync(sql)).Should().Be(1);
    }

    private static async Task IsAsync(Task<HttpResponseMessage> request, HttpStatusCode expected)
    {
        using var response = await request;
        response.StatusCode.Should().Be(expected, await response.Content.ReadAsStringAsync());
    }
}
