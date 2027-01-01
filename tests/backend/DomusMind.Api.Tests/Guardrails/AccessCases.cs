using DomusMind.Contracts.Chats.Telegram;
using System.Net;
using System.Net.Http.Json;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Calendar.Contracts;

namespace DomusMind.Api.Tests.Guardrails;

/// <summary>One caller of one endpoint. <see cref="Problem"/> reads the real response and says what is wrong, or null when it is right.</summary>
internal sealed record AccessCase(string Endpoint, string Caller, Func<Task<string?>> Problem)
{
    public string Subject => $"{Endpoint}: {Caller}";

    public async Task<KnownViolations.Finding?> RunAsync() => await Problem() is { } problem ? new(Subject, problem) : null;
}

/// <summary>
/// The refusals that the product model asks for. Every endpoint whose audience is an owner, a manager or a rule needs at least one here.
/// </summary>
internal sealed class AccessCases(Household home, Household neighbours)
{
    private const string Members = "/api/families/{familyId:guid}/members/{memberId:guid}";
    private const string Connections = Members + "/external-calendar-connections";
    private const string Connection = Connections + "/{connectionId:guid}";
    private const string EntrySharing = Members + "/external-calendar-entries/{entryId:guid}/sharing";
    private const string FeedSharing = Connection + "/feeds/{feedId:guid}/sharing";
    private const string ConnectionEntrySharing = Connection + "/entries/{entryId:guid}/sharing";
    private const string CalendarStatuses = "/api/families/{familyId:guid}/external-calendar-statuses";
    private const string HomeClassification = "/api/home/classification-offers/{id:guid}";
    private const string Event = "/api/events/{id:guid}";

    private const string Gmail = "/api/personal/gmail/connections";

    public IReadOnlyList<AccessCase> All =>
    [
        .. GmailCalls(home.Child),
        // BR-CHAT-MEMBER-ACCESS
        new("GET /api/families/{familyId:guid}/telegram/history", "a member outside the group", async () =>
            Unrefused(await home.Adult.Client.GetAsync($"/api/families/{home.Id}/telegram/history"))),
        new("DELETE /api/families/{familyId:guid}/telegram/history/{pairingId:guid}/{generation:long}", "a child", async () =>
            Unrefused(await home.Child.Client.DeleteAsync($"/api/families/{home.Id}/telegram/history/{Guid.NewGuid()}/1"))),
        // BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
        .. ImportedEntryReads("another adult", home.Adult, home.Manager),
        .. ImportedEntryReads("a child", home.Adult, home.Child),
        .. ImportedEntryReads("an adult who is no manager, on a child's account", home.Child, home.Adult),
        // BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
        .. ConnectionCalls("another adult", home, home.Adult, home.Manager),
        .. ConnectionCalls("a child", home, home.Adult, home.Child),
        .. ConnectionCalls("a parent, on the child's account", home, home.Child, home.Manager),
        .. ConnectionCalls("another household", neighbours, home.Adult, neighbours.Manager),
        .. SharingCalls("another adult", home.Manager),
        .. SharingCalls("another household", neighbours.Manager),
        new($"GET {CalendarStatuses}", "another adult", async () =>
            Unrefused(await home.Adult.Client.GetAsync($"/api/families/{home.Id}/external-calendar-statuses"))),
        new($"GET {CalendarStatuses}", "another household", async () =>
            Unrefused(await neighbours.Manager.Client.GetAsync($"/api/families/{home.Id}/external-calendar-statuses"))),
        .. HomeClassificationCalls("another adult", home.Adult),
        .. HomeClassificationCalls("another household", neighbours.Manager),
        // BR-CALENDAR-WHO-PLANS-FOR-WHOM
        .. PlanChanges("a child, on a parent's Plan", home.Child),
        .. PlanChanges("another household", neighbours.Manager),
        new("POST /api/events", "a child, for a parent", async () =>
            Unrefused(await home.Child.Client.PostAsJsonAsync("/api/events", home.PlanFor(home.Adult.MemberId)))),
        // BR-CALENDAR-SUBSCRIPTION-ACCESS
        RevokesSubscription("another adult", home.Manager),
        RevokesSubscription("another household", neighbours.Manager),
        // BR-FAMILY-ACTION-CONFIRMATION
        ChatDecision("shopping", "confirm", "Add milk"),
        ChatDecision("shopping", "undo", "Add milk"),
        ChatDecision("plan", "confirm", "Schedule practice on 2030-05-04 at 20:00"),
        ChatDecision("plan", "cancel", "Schedule practice on 2030-05-04 at 20:00"),
        // BR-RECURRING-AGENT-ASSIGNMENT
        new("POST /api/agents/assignments/preview", "another adult", async () =>
            Unrefused(await home.Adult.Client.PostAsJsonAsync("/api/agents/assignments/preview",
                new { agent = "owl", prompt = "Read the Agenda", timeZoneId = "Europe/Madrid",
                    schedule = new[] { new { days = new[] { 1 }, atLocal = "08:00" } },
                    sources = new[] { "agenda" }, destination = "telegram-family-group" }))),
        // BR-NAMED-AGENT-INSTANCES
        new("PUT /api/agents/{id}/name", "a child", async () =>
            Unrefused(await home.Child.Client.PutAsJsonAsync("/api/agents/owl/name", new { displayName = "Unpermitted" }))),
        new("PUT /api/agents/{id}/name", "another adult", async () =>
            Unrefused(await home.Adult.Client.PutAsJsonAsync("/api/agents/owl/name", new { displayName = "Unpermitted" }))),
        // BR-FAMILY-MANAGERS-ADMINISTER
        .. Administration("an adult who is no manager", home.Adult),
        .. Administration("a child", home.Child),
        .. Administration("another household", neighbours.Manager),
        // BR-CALENDAR-PARTICIPANT-IN-HOUSEHOLD
        new("POST /api/events", "a participant from another household", async () =>
            Unrefused(await home.Manager.Client.PostAsJsonAsync("/api/events", home.PlanFor(neighbours.Adult.MemberId)), invalidInput: true)),
        new($"POST {Event}/participants", "a participant from another household", async () =>
        {
            var plan = await home.PlanAsync(home.Manager, home.Manager.MemberId);
            return Unrefused(await home.Manager.Client.PostAsJsonAsync($"/api/events/{plan}/participants",
                new AddEventParticipantRequest(neighbours.Adult.MemberId)), invalidInput: true);
        }),
    ];

    private AccessCase ChatDecision(string kind, string action, string text) =>
        new($"POST /api/agent-requests/{{id:guid}}/{kind}/{action}", "another adult", async () =>
        {
            using var request = await home.Adult.Client.PostAsJsonAsync("/api/agent-requests", new { text });
            request.EnsureSuccessStatusCode();
            var id = (await request.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetGuid();
            using var response = await home.Manager.Client.PostAsync($"/api/agent-requests/{id}/{kind}/{action}", null);
            return Unrefused(response);
        });
    private static IEnumerable<AccessCase> GmailCalls(Person child)
    {
        const string callback = "https://app.example.test/settings/oauth/gmail/callback";
        yield return new($"GET {Gmail}", "a child", async () =>
            Unrefused(await child.Client.GetAsync(Gmail)));
        yield return new($"GET {Gmail}/auth-url", "a child", async () =>
            Unrefused(await child.Client.GetAsync($"{Gmail}/auth-url?redirectUri={Uri.EscapeDataString(callback)}")));
        yield return new($"POST {Gmail}", "a child", async () =>
            Unrefused(await child.Client.PostAsJsonAsync(Gmail, new { authorizationCode = "code", state = "state", redirectUri = callback })));
        yield return new($"DELETE {Gmail}/{{id:guid}}", "a child", async () =>
            Unrefused(await child.Client.DeleteAsync($"{Gmail}/{Guid.NewGuid():D}")));
    }

    private AccessCase RevokesSubscription(string caller, Person actor) => new("DELETE /api/calendar/subscriptions/{subscriptionId:guid}", caller, async () =>
        Unrefused(await actor.Client.DeleteAsync($"/api/calendar/subscriptions/{await SubscriptionAsync()}")));

    private async Task<Guid> SubscriptionAsync()
    {
        using var created = await home.Adult.Client.PostAsJsonAsync("/api/calendar/subscriptions", new CreateCalendarSubscriptionRequest(home.Id, "Phone", null));
        created.EnsureSuccessStatusCode();
        return (await created.Content.ReadFromJsonAsync<CreateCalendarSubscriptionResponse>())!.Id;
    }

    /// <summary>A refusal says no. A conflict, an error or any other answer means the caller got past the access check.</summary>
    internal static bool IsRefusal(HttpResponseMessage response, bool invalidInput = false) =>
        response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound
        || invalidInput && response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity;

    private static string? Unrefused(HttpResponseMessage response, bool invalidInput = false) =>
        IsRefusal(response, invalidInput) ? null : $"is answered {(int)response.StatusCode}";

    private IEnumerable<AccessCase> ImportedEntryReads(string caller, Person owner, Person reader)
    {
        var day = Household.Day.ToString("yyyy-MM-dd");
        var member = $"/api/families/{home.Id}/members/{owner.MemberId}";
        yield return new("GET /api/families/{familyId:guid}/weekly-grid", caller, async () =>
        {
            var entry = await home.ImportAsync(owner, sensitivity: "private");
            return await DisclosedAsync(reader, $"/api/families/{home.Id}/weekly-grid?weekStart={day}", entry.Title);
        });
        yield return new($"GET {Members}/agenda", caller, async () =>
        {
            var entry = await home.ImportAsync(owner, sensitivity: "private");
            return await DisclosedAsync(reader, $"{member}/agenda?from={day}&to={day}", entry.Title);
        });
        yield return new($"GET {Members}/external-calendar-entries/{{entryId:guid}}", caller, async () =>
        {
            var entry = await home.ImportAsync(owner, sensitivity: "private");
            return await DisclosedAsync(reader, $"{member}/external-calendar-entries/{entry.EntryId}", entry.Title);
        });
    }

    private static async Task<string?> DisclosedAsync(Person reader, string path, string secret)
    {
        using var response = await reader.Client.GetAsync(path);
        if ((int)response.StatusCode is 400 or >= 500) return $"is answered {(int)response.StatusCode}, which proves nothing";
        return (await response.Content.ReadAsStringAsync()).Contains(secret, StringComparison.OrdinalIgnoreCase) ? "sees the entry" : null;
    }

    /// <summary>The callers the model admits. Without them, every refusal above would also pass on an API that refuses everybody.</summary>
    public IReadOnlyList<AccessCase> Admitted
    {
        get
        {
            var day = Household.Day.ToString("yyyy-MM-dd");
            var member = $"/api/families/{home.Id}/members/{home.Adult.MemberId}";
            var child = $"/api/families/{home.Id}/members/{home.Child.MemberId}";
            AccessCase Reads(string endpoint, string caller, Func<ImportedEntry, string> path, Func<ImportedEntry, string> text,
                Person? owner = null, Person? reader = null) => new(endpoint, caller, async () =>
            {
                var entry = await home.ImportAsync(owner ?? home.Adult);
                using var response = await (reader ?? home.Adult).Client.GetAsync(path(entry));
                if (!response.IsSuccessStatusCode) return $"is answered {(int)response.StatusCode}";
                return (await response.Content.ReadAsStringAsync()).Contains(text(entry), StringComparison.OrdinalIgnoreCase) ? null : "does not see it";
            });
            AccessCase Changes(string endpoint, string caller, Func<Task<HttpResponseMessage>> send) => new(endpoint, caller, async () =>
                await send() is { IsSuccessStatusCode: false } response ? $"is answered {(int)response.StatusCode}" : null);

            return
            [
                Reads($"GET {Members}/agenda", "the owner", _ => $"{member}/agenda?from={day}&to={day}", entry => entry.Title),
                Reads($"GET {Members}/external-calendar-entries/{{entryId:guid}}", "the owner", entry => $"{member}/external-calendar-entries/{entry.EntryId}", entry => entry.Title),
                Reads($"GET {Members}/external-calendar-entries/{{entryId:guid}}", "a manager, on a child's account",
                    entry => $"{child}/external-calendar-entries/{entry.EntryId}", entry => entry.Title, home.Child, home.Manager),
                Reads($"GET {Connections}", "the owner", _ => $"{member}/external-calendar-connections", entry => entry.AccountEmail),
                new($"GET {CalendarStatuses}", "a household manager", async () =>
                {
                    var entry = await home.ImportAsync(home.Adult);
                    using var response = await home.Manager.Client.GetAsync($"/api/families/{home.Id}/external-calendar-statuses");
                    if (!response.IsSuccessStatusCode) return $"is answered {(int)response.StatusCode}";
                    var statuses = await response.Content.ReadFromJsonAsync<HouseholdCalendarConnectionStatusResponse[]>();
                    return statuses?.Any(status => status.MemberId == home.Adult.MemberId) == true
                        && !(await response.Content.ReadAsStringAsync()).Contains(entry.AccountEmail, StringComparison.OrdinalIgnoreCase)
                        ? null : "does not see a status-only summary";
                }),
                .. SharingCalls("the owner", home.Adult, permitted: true),
                .. HomeClassificationCalls("the requesting manager", home.Manager, permitted: true),
                Changes($"DELETE {Connection}", "the owner", async () =>
                    await home.Adult.Client.DeleteAsync($"{member}/external-calendar-connections/{(await home.ImportAsync(home.Adult)).ConnectionId}")),
                Changes("POST /api/events", "an adult, for the family", () =>
                    home.Adult.Client.PostAsJsonAsync("/api/events", home.PlanFor(home.Manager.MemberId, home.Child.MemberId))),
                Changes("POST /api/events", "a child, for themselves", () => home.Child.Client.PostAsJsonAsync("/api/events", home.PlanFor(home.Child.MemberId))),
                Changes("DELETE /api/calendar/subscriptions/{subscriptionId:guid}", "the owner", async () =>
                    await home.Adult.Client.DeleteAsync($"/api/calendar/subscriptions/{await SubscriptionAsync()}")),
                Changes($"POST {Event}/cancel", "an adult, on another's Plan", async () =>
                    await home.Adult.Client.PostAsync($"/api/events/{await home.PlanAsync(home.Manager, home.Manager.MemberId)}/cancel", null)),
            ];
        }
    }

    private IEnumerable<AccessCase> SharingCalls(string caller, Person actor, bool permitted = false)
    {
        var member = $"/api/families/{home.Id}/members/{home.Adult.MemberId}";
        AccessCase Call(string endpoint, Func<ImportedEntry, Task<HttpResponseMessage>> send) =>
            new(endpoint, caller, async () =>
            {
                using var response = await send(await home.ImportAsync(home.Adult));
                return Answer(response, permitted);
            });

        yield return Call($"GET {EntrySharing}", entry =>
            actor.Client.GetAsync($"{member}/external-calendar-entries/{entry.EntryId}/sharing"));
        yield return Call($"PUT {FeedSharing}", entry =>
            actor.Client.PutAsJsonAsync($"{member}/external-calendar-connections/{entry.ConnectionId}/feeds/{entry.FeedId}/sharing",
                new CalendarSharingRequest("full", null)));
        yield return Call($"PUT {ConnectionEntrySharing}", entry =>
            actor.Client.PutAsJsonAsync($"{member}/external-calendar-connections/{entry.ConnectionId}/entries/{entry.EntryId}/sharing",
                new CalendarSharingRequest("full", null)));
    }

    private IEnumerable<AccessCase> HomeClassificationCalls(string caller, Person actor, bool permitted = false)
    {
        yield return new($"GET {HomeClassification}", caller, async () =>
        {
            var id = await home.AppliedHomeClassificationAsync();
            using var response = await actor.Client.GetAsync($"/api/home/classification-offers/{id}");
            return Answer(response, permitted);
        });
        yield return new($"POST {HomeClassification}/confirm", caller, async () =>
        {
            var id = await home.AppliedHomeClassificationAsync();
            using var response = await actor.Client.PostAsync($"/api/home/classification-offers/{id}/confirm", null);
            return Answer(response, permitted);
        });
    }

    private static string? Answer(HttpResponseMessage response, bool permitted) =>
        permitted ? response.IsSuccessStatusCode ? null : $"is answered {(int)response.StatusCode}" : Unrefused(response);

    /// <summary>
    /// Every call is about the manager, whom nobody else may change. Without an OIDC provider the invitation endpoints do not exist;
    /// AccessBehaviours checks who may use them in an installation that has one.
    /// </summary>
    private IEnumerable<AccessCase> Administration(string caller, Person actor)
    {
        var people = $"/api/families/{home.Id}/members";
        var person = $"{people}/{home.Manager.MemberId}";
        AccessCase Call(string endpoint, Func<HttpClient, Task<HttpResponseMessage>> send) =>
            new(endpoint, caller, async () => Unrefused(await send(actor.Client)));
        const string all = "/api/families/{familyId:guid}/members";

        yield return Call($"POST {all}", client => client.PostAsJsonAsync(people, new AddMemberRequest("Lucia", "Child")));
        yield return Call($"POST {all}/invite", client =>
            client.PostAsJsonAsync($"{people}/invite", new InviteMemberRequest("Lucia", "Child", null, false, "lucia", "Synthetic-1")));
        yield return Call($"PUT {Members}", client => client.PutAsJsonAsync(person, new UpdateMemberRequest("Other", "Adult", null, false)));
        yield return Call($"PATCH {Members}/profile", client =>
            client.PatchAsJsonAsync($"{person}/profile", new UpdateMemberProfileRequest("Other", null, null, null, null, null)));
        yield return Call($"PUT {Members}/access-invitation", client => client.PutAsJsonAsync($"{person}/access-invitation", new { email = "other@example.test" }));
        yield return Call($"DELETE {Members}/access-invitation", client => client.DeleteAsync($"{person}/access-invitation"));
        yield return Call($"POST {Members}/provision-access", client =>
            client.PostAsJsonAsync($"{person}/provision-access", new ProvisionMemberAccessRequest("other@example.test", null)));
        yield return Call($"POST {Members}/link-account", client =>
            client.PostAsJsonAsync($"{person}/link-account", new LinkMemberAccountRequest("other", "Synthetic-1")));
        foreach (var action in new[] { "disable-access", "enable-access", "regenerate-password" })
            yield return Call($"POST {Members}/{action}", client => client.PostAsync($"{person}/{action}", null));
        yield return Call("PUT /api/families/{familyId:guid}/telegram/assistance", client =>
            client.PutAsJsonAsync($"/api/families/{home.Id}/telegram/assistance", new SetTelegramAssistanceRequest(Guid.NewGuid(), 1, "synthetic", true)));
        yield return Call("POST /api/families/{familyId:guid}/telegram/shared-agenda/retry", client =>
            client.PostAsJsonAsync($"/api/families/{home.Id}/telegram/shared-agenda/retry", new RetryTelegramSummaryRequest(1)));
        yield return Call("PUT /api/families/{familyId:guid}/settings", client =>
            client.PutAsJsonAsync($"/api/families/{home.Id}/settings", new UpdateFamilySettingsRequest("Other", "en", null, null)));
    }

    private IEnumerable<AccessCase> ConnectionCalls(string caller, Household route, Person owner, Person actor)
    {
        var connections = $"/api/families/{route.Id}/members/{owner.MemberId}/external-calendar-connections";
        const string redirect = "https://app.example.test/calendar/callback";
        AccessCase Call(string endpoint, Func<ImportedEntry, Task<HttpResponseMessage>> send) =>
            new(endpoint, caller, async () => Unrefused(await send(await home.ImportAsync(owner))));

        yield return new($"GET {Connections}", caller, async () => Unrefused(await actor.Client.GetAsync(connections)));
        yield return new($"GET {Connections}/outlook/auth-url", caller, async () =>
            Unrefused(await actor.Client.GetAsync($"{connections}/outlook/auth-url?redirectUri={Uri.EscapeDataString(redirect)}")));
        yield return new($"POST {Connections}/outlook", caller, async () =>
            Unrefused(await actor.Client.PostAsJsonAsync($"{connections}/outlook",
                new ConnectOutlookAccountRequest("authorization-code", "state", redirect, null, null))));
        const string googleCallback = "https://app.example.test/settings/oauth/google-calendar/callback";
        yield return new($"GET {Connections}/google/auth-url", caller, async () =>
            Unrefused(await actor.Client.GetAsync($"{connections}/google/auth-url?redirectUri={Uri.EscapeDataString(googleCallback)}")));
        yield return new($"POST {Connections}/google", caller, async () =>
            Unrefused(await actor.Client.PostAsJsonAsync($"{connections}/google",
                new ConnectGoogleCalendarRequest("authorization-code", "state", googleCallback, null))));
        yield return Call($"GET {Connection}", entry => actor.Client.GetAsync($"{connections}/{entry.ConnectionId}"));
        yield return Call($"PUT {Connection}", entry => actor.Client.PutAsJsonAsync($"{connections}/{entry.ConnectionId}",
            new ConfigureExternalCalendarConnectionRequest([], 90, true, 60)));
        yield return Call($"DELETE {Connection}", entry => actor.Client.DeleteAsync($"{connections}/{entry.ConnectionId}"));
        yield return Call($"POST {Connection}/sync", entry => actor.Client.PostAsJsonAsync($"{connections}/{entry.ConnectionId}/sync",
            new SyncExternalCalendarConnectionRequest("manual")));
        yield return Call($"POST {Connections}/sync", _ => actor.Client.PostAsJsonAsync($"{connections}/sync",
            new SyncExternalCalendarConnectionRequest("manual")));
    }

    private IEnumerable<AccessCase> PlanChanges(string caller, Person actor)
    {
        AccessCase Change(string endpoint, Func<Guid, Task<HttpResponseMessage>> send) =>
            new(endpoint, caller, async () => Unrefused(await send(await home.PlanAsync(home.Manager, home.Manager.MemberId))));

        yield return Change($"POST {Event}/cancel", plan => actor.Client.PostAsync($"/api/events/{plan}/cancel", null));
        yield return Change($"POST {Event}/reschedule", plan => actor.Client.PostAsJsonAsync($"/api/events/{plan}/reschedule",
            new RescheduleEventRequest("2027-03-11", "18:00", "2027-03-11", "19:00", "Dentist", null, "#3B82F6")));
        yield return Change($"POST {Event}/participants", plan => actor.Client.PostAsJsonAsync($"/api/events/{plan}/participants",
            new AddEventParticipantRequest(home.Child.MemberId)));
        yield return Change($"DELETE {Event}/participants/{{memberId:guid}}", plan =>
            actor.Client.DeleteAsync($"/api/events/{plan}/participants/{home.Manager.MemberId}"));
        yield return Change($"POST {Event}/reminders", plan => actor.Client.PostAsJsonAsync($"/api/events/{plan}/reminders", new AddReminderRequest(30)));
        yield return new($"DELETE {Event}/reminders/{{minutesBefore:int}}", caller, async () =>
        {
            var plan = await home.PlanAsync(home.Manager, home.Manager.MemberId);
            (await home.Manager.Client.PostAsJsonAsync($"/api/events/{plan}/reminders", new AddReminderRequest(30))).EnsureSuccessStatusCode();
            return Unrefused(await actor.Client.DeleteAsync($"/api/events/{plan}/reminders/30"));
        });
        yield return new($"PUT {Event}/reminders/{{minutesBefore:int}}", caller, async () =>
        {
            var plan = await home.PlanAsync(home.Manager, home.Manager.MemberId);
            (await home.Manager.Client.PostAsJsonAsync($"/api/events/{plan}/reminders", new AddReminderRequest(30))).EnsureSuccessStatusCode();
            return Unrefused(await actor.Client.PutAsJsonAsync($"/api/events/{plan}/reminders/30", new SetReminderRequest(false)));
        });
    }
}
