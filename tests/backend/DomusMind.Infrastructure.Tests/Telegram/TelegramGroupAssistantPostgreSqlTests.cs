using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Shared;
using DomusMind.Modules.Calendar.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>What the assistant may read for the group once a manager allows it, whatever the model asks for.</summary>
public sealed class TelegramGroupAssistantPostgreSqlTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [TelegramPostgreSqlFact]
    public async Task The_permission_has_no_expiry_keeps_the_schedule_and_ends_when_it_is_withdrawn()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await StartAsync(f, publish: true);
        await AllowAsync(f, true);
        f.Clock.Now = f.Clock.Now.AddDays(60);
        await RenewLeaseAsync(f);

        Assert.Equal("Synthetic answer", (await AskAsync(h, "@fixture_bot Synthetic question", 500)).Split('\n')[^1]);
        var settings = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.True(settings.AssistantAllowed);
        Assert.True(settings.Publishing);

        await AllowAsync(f, false);
        Assert.Contains("no puedo interpretar", await AskAsync(h, "@fixture_bot Synthetic question", 501));
        Assert.Equal(1, model.Calls);
        settings = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.True(settings.ConsentCurrent);
        Assert.True(settings.Publishing);
    }

    [TelegramPostgreSqlFact]
    public async Task Only_a_manager_allows_the_assistant_for_the_current_consent()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await StartAsync(f);
        var settings = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        var disclosure = (await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId))).Disclosures.Revision;
        AllowTelegramAssistant.Command Command(Guid user, long revision, string shown) =>
            new(f.FamilyId, user, new(settings.GrantId!.Value, revision, shown, true));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Send(Command(f.MemberId, settings.GrantRevision!.Value, disclosure)));
        await RefusedAsync(Command(f.ManagerId, settings.GrantRevision!.Value + 1, disclosure), "configuration_changed");
        await RefusedAsync(Command(f.ManagerId, settings.GrantRevision!.Value, "earlier"), "disclosures_changed");
        Assert.False((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).AssistantAllowed);

        async Task RefusedAsync(AllowTelegramAssistant.Command command, string code) =>
            Assert.Equal(code, (await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(command))).Code);
    }

    [TelegramPostgreSqlFact]
    public async Task The_assistant_reads_the_same_complete_day_as_the_direct_command()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await StartAsync(f);
        await AllowAsync(f, true);
        await AddRoutineAsync(f, h.Day);
        await AddNoteAsync(f, h.Day);

        var direct = await AskAsync(h, "/today@fixture_bot", 510);
        var day = await ReadAsync(f, h, model, h.Day, h.Day, mine: false, 511);
        var period = await ReadAsync(f, h, model, h.Day, h.Day.AddDays(1), mine: false, 512);

        foreach (var title in new[] { "Cita compartida", "Tarea compartida", "Pan compartido", "Sacar la basura", "Vienen los abuelos" })
        {
            Assert.Contains(title, direct);
            Assert.Contains(day.Rows, row => row.Title == title);
            Assert.Contains(period.Rows, row => row.Title == title);
        }
        Assert.Contains(period.Rows, row => row.Title == "Sacar la basura" && row.Date == h.Day.AddDays(1));
    }

    [TelegramPostgreSqlFact]
    public async Task Connected_calendars_show_busy_time_and_only_the_requester_gets_their_own_details()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await StartAsync(f);
        await AllowAsync(f, true);
        var memberId = await OtherAdultAsync(f);
        await ConnectAsync(f, f.ManagerPersonId, h.Day, ("REVISION DEL PROYECTO", "normal", 7), ("CITA PRIVADA", "private", 9));
        await ConnectAsync(f, memberId, h.Day, ("ENTREVISTA AJENA", "normal", 11));

        var direct = await AskAsync(h, "/today@fixture_bot", 520);
        var household = await ReadAsync(f, h, model, h.Day, h.Day, mine: false, 521);
        var own = await ReadAsync(f, h, model, h.Day, h.Day, mine: true, 522);

        Assert.Contains("Ocupado", direct);
        Assert.All(["REVISION DEL PROYECTO", "CITA PRIVADA", "ENTREVISTA AJENA"], title => Assert.DoesNotContain(title, direct));
        var busy = household.Rows.Where(row => row.Kind == "Calendario personal").ToArray();
        Assert.All(busy, row => Assert.Equal("Ocupado", row.Title));
        Assert.Equal(2, busy.Select(row => row.PersonName).Distinct().Count());

        var mine = own.Rows.Where(row => row.Kind == "Calendario personal").ToArray();
        Assert.Single(mine.Select(row => row.PersonName).Distinct());
        // 07:00 UTC is 08:00 in Madrid in winter and 09:00 in summer.
        var expected = TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(h.Day.ToDateTime(new(7, 0), DateTimeKind.Utc),
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid")));
        Assert.Contains(mine, row => row.Title == "REVISION DEL PROYECTO" && row.Time == expected);
        Assert.DoesNotContain(mine, row => row.Title is "CITA PRIVADA" or "ENTREVISTA AJENA");
    }

    [TelegramPostgreSqlFact]
    public async Task An_answer_says_whose_calendar_has_stopped_updating()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await StartAsync(f);
        await AllowAsync(f, true);
        Assert.DoesNotContain("sin actualizar", (await ReadAsync(f, h, model, h.Day, h.Day, mine: false, 530)).Coverage);

        await using (var db = f.Open())
        {
            await db.CalendarContext.Set<ExternalCalendarConnection>().ExecuteUpdateAsync(set =>
                set.SetProperty(connection => connection.Status, ExternalCalendarConnectionStatus.AuthExpired));
        }
        Assert.Contains("sin actualizar", (await ReadAsync(f, h, model, h.Day, h.Day, mine: false, 531)).Coverage);
    }

    [TelegramPostgreSqlFact]
    public Task Without_a_model_a_message_explains_it_and_offers_the_direct_reads() => OffersDirectReadsAsync(allowed: true);

    [TelegramPostgreSqlFact]
    public Task Without_permission_the_model_is_not_called_and_the_direct_reads_are_offered() => OffersDirectReadsAsync(allowed: false);

    private static async Task OffersDirectReadsAsync(bool allowed)
    {
        var model = new TelegramFixtureConversation { Script = (_, _) => Task.FromResult<Modules.Platform.Contracts.TelegramPlanningReply?>(null) };
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await StartAsync(f);
        if (allowed) await AllowAsync(f, true);

        var answer = await AskAsync(h, "@fixture_bot Añade 2 litros de leche", 540);

        Assert.Contains("Ahora no puedo interpretar el mensaje.", answer);
        Assert.Equal(["Agenda de hoy", "Agenda de mañana", "Listas compartidas"], f.Messages.Keyboards.Last().Buttons.Select(button => button.Text));
        Assert.Equal(allowed ? 1 : 0, model.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task An_assignment_review_shows_the_verified_group_and_refuses_a_withdrawn_grant()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await StartAsync(f);
        await using var scope = f.Services.CreateAsyncScope();
        var reviewer = ActivatorUtilities.CreateInstance<TelegramRecurringAgendaAudience>(scope.ServiceProvider);
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;

        var group = await reviewer.ReviewAsync(f.FamilyId, f.ManagerId, CancellationToken.None);
        Assert.NotNull(group);
        Assert.Equal(pairing.ChatTitle, group.Conversation);
        Assert.Single(group.Recipients);
        Assert.Null(await reviewer.ReviewAsync(f.FamilyId, f.MemberId, CancellationToken.None));

        var settings = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        await f.Send(new RevokeTelegramSharedAgendaCommand(f.FamilyId, f.ManagerId,
            new(settings.GrantId!.Value, settings.GrantRevision!.Value)));
        Assert.Null(await reviewer.ReviewAsync(f.FamilyId, f.ManagerId, CancellationToken.None));
        Assert.Empty(f.Messages.Sent);
    }

    private static async Task<TelegramAnswerHarness> StartAsync(TelegramDatabaseFixture f, bool publish = false)
    {
        var harness = await TelegramAnswerHarness.CreateAsync(f);
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        await using (var db = f.Open())
        {
            var household = await db.Families.SingleAsync(item => item.Id == FamilyId.From(f.FamilyId));
            household.UpdateSettings(household.Name, "es", null, null, f.Clock.Now.UtcDateTime, "Europe/Madrid");
            await db.SaveFamiliesAsync();
            await db.SaveChangesAsync();
        }
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        var disclosure = (await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId))).Disclosures.Revision;
        await f.Send(new SaveTelegramSharedAgendaCommand(f.FamilyId, f.ManagerId,
            new(pairing.Id, pairing.Generation, null, null, disclosure, true, publish, "09:00")));
        return harness;
    }

    private static async Task AllowAsync(TelegramDatabaseFixture f, bool allow)
    {
        var settings = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        var disclosure = (await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId))).Disclosures.Revision;
        await f.Send(new AllowTelegramAssistant.Command(f.FamilyId, f.ManagerId,
            new(settings.GrantId!.Value, settings.GrantRevision!.Value, disclosure, allow)));
    }

    private static async Task<TelegramReadProjection> ReadAsync(TelegramDatabaseFixture f, TelegramAnswerHarness h, TelegramFixtureConversation model,
        DateOnly from, DateOnly to, bool mine, long update)
    {
        TelegramReadProjection? read = null;
        model.UseTool(f, ToolNames.ReadAgenda, new { from, to, mine }, "Synthetic day",
            result => read = JsonSerializer.Deserialize<TelegramReadProjection>(result.Output, Web));
        await AskAsync(h, "@fixture_bot Synthetic day request", update);
        return read!;
    }

    private static async Task<string> AskAsync(TelegramAnswerHarness h, string text, long update)
    {
        var before = h.Fixture.Messages.Sent.Count;
        var id = await h.Mention(text, update);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        return string.Join('\n', h.Fixture.Messages.Sent.Skip(before).Select(message => message.Text));
    }

    private static async Task RenewLeaseAsync(TelegramDatabaseFixture f)
    {
        await using var db = f.Open();
        await db.Set<TelegramStreamRecord>().ExecuteUpdateAsync(set => set
            .SetProperty(stream => stream.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60))
            .SetProperty(stream => stream.LastPollAtUtc, f.Clock.Now.UtcDateTime));
    }

    private static async Task AddRoutineAsync(TelegramDatabaseFixture f, DateOnly day)
    {
        await using var db = f.OpenTasks();
        db.Set<Routine>().Add(Routine.Create(RoutineId.New(), FamilyId.From(f.FamilyId), RoutineName.Create("Sacar la basura"),
            RoutineScope.Household, HexColor.From("#AABBCC"), RoutineSchedule.Daily(new TimeOnly(21, 0)), [], day.AddDays(-1).ToDateTime(new(8, 0), DateTimeKind.Utc)));
        await db.SaveChangesAsync();
    }

    private static async Task AddNoteAsync(TelegramDatabaseFixture f, DateOnly day)
    {
        await using var db = f.Open();
        db.CalendarContext.Set<TimelineNote>().Add(TimelineNote.Create(TimelineNoteId.New(), FamilyId.From(f.FamilyId), day, "Vienen los abuelos"));
        await db.SaveCalendarAsync();
    }

    private static async Task ConnectAsync(TelegramDatabaseFixture f, Guid member, DateOnly day, params (string Title, string Sensitivity, int Hour)[] entries)
    {
        var now = f.Clock.Now.UtcDateTime;
        await using var db = f.Open();
        var connection = ExternalCalendarConnection.Connect(ExternalCalendarConnectionId.New(), FamilyId.From(f.FamilyId), MemberId.From(member),
            ExternalCalendarProvider.Microsoft, Guid.NewGuid().ToString(), "calendar@fixture.invalid", null, null, now);
        connection.AddOrUpdateFeed("synthetic-feed", "Calendar", true, true, now);
        db.ExternalCalendarConnections.Add(connection);
        foreach (var (title, sensitivity, hour) in entries)
        {
            var start = day.ToDateTime(new(hour, 0), DateTimeKind.Utc);
            db.CalendarContext.Set<ExternalCalendarEntry>().Add(new()
            {
                Id = Guid.NewGuid(), ConnectionId = connection.Id.Value, FeedId = connection.Feeds.Single().Id, Provider = "microsoft",
                ExternalEventId = title, Title = title, ProviderSensitivity = sensitivity, StartsAtUtc = start, EndsAtUtc = start.AddHours(1),
                Status = "busy", LastSeenAtUtc = now, CreatedAtUtc = now, UpdatedAtUtc = now,
            });
        }
        await db.SaveCalendarAsync();
    }

    private static async Task<Guid> OtherAdultAsync(TelegramDatabaseFixture f)
    {
        await using var scope = f.Services.CreateAsyncScope();
        var members = await scope.ServiceProvider.GetRequiredService<DomusMind.Modules.Family.Contracts.IHouseholdReader>().GetMembersAsync(f.FamilyId, default);
        return members!.First(member => member.Id != f.ManagerPersonId).Id;
    }
}
