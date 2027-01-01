using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence.Configurations.Chats;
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
    public async Task The_decision_has_no_expiry_keeps_the_schedule_and_ends_when_it_is_withdrawn()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true);
        await f.SummaryAsync();
        f.Clock.Now = f.Clock.Now.AddDays(60);
        await RenewLeaseAsync(f);

        Assert.Equal("Synthetic answer", (await AskAsync(h, "@fixture_bot Synthetic question", 500)).Split('\n')[^1]);
        var settings = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.True(settings.ConsentCurrent);
        Assert.True(settings.Publishing);

        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        await f.Send(new TelegramGroupAssistance.Command(f.FamilyId, f.ManagerId,
            new(pairing.Id, pairing.Generation, (await f.DisclosureAsync()).Revision, false)));
        await h.Process([TelegramIngressPrivacyTests.Update("@fixture_bot Synthetic question",
            new[] { new { type = "mention", offset = 0, length = 12 } }, updateId: 501, sent: f.Clock.Now.UtcDateTime)]);
        await using var db = f.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(item => item.UpdateId == 501));
        Assert.Equal(1, model.Calls);
        Assert.Equal("Verified", (await db.Set<TelegramPairingRecord>().SingleAsync()).State);
        settings = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.False(settings.ConsentCurrent);
        Assert.False(settings.Publishing);
    }

    [TelegramPostgreSqlFact]
    public async Task The_assistant_reads_the_same_complete_day_as_the_direct_command()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true);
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
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true);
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
    public async Task Personal_calendars_and_failures_are_visible_only_in_the_owners_private_read()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true);
        await ConnectAsync(f, f.ManagerPersonId, h.Day, ("Personal Outlook", "normal", 7));
        await ConnectAsync(f, f.ManagerPersonId, h.Day, ExternalCalendarProvider.Google, ("Personal Google", "normal", 9));
        await using (var db = f.Open())
        {
            foreach (var connection in await db.CalendarContext.Set<ExternalCalendarConnection>().Include(x => x.Feeds).ToListAsync())
            {
                connection.Feeds.Single().SetHouseholdVisibility(false, f.Clock.Now.UtcDateTime);
                connection.RecordSyncFailure("synthetic", "Synthetic failure", false, f.Clock.Now.UtcDateTime);
            }
            await db.SaveCalendarAsync();
        }

        var group = await ReadAsync(f, h, model, h.Day, h.Day, mine: true, 525);
        Assert.DoesNotContain(group.Rows, row => row.Kind == "Calendario personal");
        Assert.DoesNotContain("sin actualizar", group.Coverage);

        await using var scope = f.Services.CreateAsyncScope();
        var household = scope.ServiceProvider.GetRequiredService<DomusMind.Modules.Family.Contracts.IHouseholdReader>();
        var calendars = scope.ServiceProvider.GetRequiredService<ICalendarExternalEntryReader>();
        var access = new AuthorizedTelegramRead(new TelegramPairingRecord
        {
            FamilyId = f.FamilyId, ChatId = TelegramDatabaseFixture.HumanId, State = "Verified"
        }, new TelegramReadGrantRecord(), new TelegramReadScope(["Agenda"], TimeZoneInfo.Utc), "Manager", f.ManagerId);
        var question = new TelegramQuestion(null, h.Day, h.Day, false, true, null,
            PersonalCalendars: TelegramPersonalCalendars.Requester);
        var rows = new List<TelegramReadRow>();
        var stopped = await SharedHouseholdAgendaProjection.AddCalendarsAsync(household, calendars, access, question, rows, default);
        Assert.Contains(rows, row => row.Title == "Personal Google");
        Assert.Contains(rows, row => row.Title == "Personal Outlook");
        Assert.Single(stopped);
    }

    [TelegramPostgreSqlFact]
    public async Task Google_calendar_accounts_and_refresh_failures_join_telegram_agent_context()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true);
        await ConnectAsync(f, f.ManagerPersonId, h.Day, ("OUTLOOK EVENT", "normal", 7));
        await ConnectAsync(f, f.ManagerPersonId, h.Day, ExternalCalendarProvider.Google, ("GOOGLE EVENT", "normal", 9));

        await ConnectAsync(f, f.ManagerPersonId, h.Day, ExternalCalendarProvider.Google, ("SECOND GOOGLE EVENT", "normal", 10));
        await ConnectAsync(f, await OtherAdultAsync(f), h.Day, ExternalCalendarProvider.Google, ("OTHER GOOGLE EVENT", "normal", 11));

        await using (var db = f.Open())
        {
            await db.CalendarContext.Set<ExternalCalendarConnection>().Where(connection => connection.Provider == ExternalCalendarProvider.Google)
                .ExecuteUpdateAsync(set => set.SetProperty(connection => connection.Status, ExternalCalendarConnectionStatus.AuthExpired));
        }

        var household = await ReadAsync(f, h, model, h.Day, h.Day, mine: false, 523);
        var own = await ReadAsync(f, h, model, h.Day, h.Day, mine: true, 524);

        Assert.Contains(household.Rows, row => row.Title == "Ocupado" && row.Kind == "Calendario personal");
        Assert.Contains(own.Rows, row => row.Title == "OUTLOOK EVENT");
        Assert.DoesNotContain(household.Rows, row => row.Title == "GOOGLE EVENT");
        Assert.Contains(own.Rows, row => row.Title == "GOOGLE EVENT");
        Assert.Contains(own.Rows, row => row.Title == "SECOND GOOGLE EVENT");
        Assert.DoesNotContain(own.Rows, row => row.Title == "OTHER GOOGLE EVENT");
        Assert.Contains("sin actualizar", household.Coverage, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sin actualizar", own.Coverage, StringComparison.OrdinalIgnoreCase);
    }

    [TelegramPostgreSqlFact]
    public async Task A_mention_inside_a_question_is_answered_in_the_group_and_kept_in_its_history()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services =>
        {
            model.Register(services);
            services.AddScoped<TelegramConversationMemory>();
        });
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true);
        await ConnectAsync(f, await OtherAdultAsync(f), h.Day, ("ENTREVISTA AJENA", "normal", 11));
        TelegramReadProjection? read = null;
        model.UseTool(f, ToolNames.ReadAgenda, new { from = h.Day, to = h.Day, mine = false }, "Hoy tienes la cita compartida.",
            result => read = JsonSerializer.Deserialize<TelegramReadProjection>(result.Output, Web));
        const string question = "Oye, @fixture_bot ¿qué hay hoy?";

        var id = await h.Mention(question, 560);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);

        var answer = f.Messages.Sent.Last();
        Assert.Equal(TelegramDatabaseFixture.ChatId, answer.ChatId);
        Assert.StartsWith("Owl · Manager", answer.Text);
        Assert.Contains("Hoy tienes la cita compartida.", answer.Text);
        Assert.Contains(read!.Rows, row => row.Title == "Cita compartida");
        Assert.Equal("Ocupado", Assert.Single(read.Rows, row => row.Kind == "Calendario personal" && row.PersonName == "Participant").Title);
        Assert.DoesNotContain(read.Rows, row => row.Title.Contains("SENTINEL"));
        await using var db = f.Open();
        var kept = await db.Set<TelegramConversationTurn>().SingleAsync();
        Assert.Equal(question, kept.Request);
        Assert.Contains("Hoy tienes la cita compartida.", kept.Answer);
        Assert.Equal(2, await db.CalendarEvents.CountAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task An_answer_says_whose_calendar_has_stopped_updating()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true);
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
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: allowed);

        var answer = await AskAsync(h, "@fixture_bot Añade 2 litros de leche", 540);

        Assert.Contains("Ahora no puedo interpretar el mensaje.", answer);
        Assert.Equal(["Agenda de hoy", "Agenda de mañana", "Listas compartidas"], f.Messages.Keyboards.Last().Buttons.Select(button => button.Text));
        Assert.Equal(allowed ? 1 : 0, model.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task An_assignment_review_shows_the_verified_group_and_refuses_a_withdrawn_grant()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await TelegramAnswerHarness.CreateAsync(f);
        await using var scope = f.Services.CreateAsyncScope();
        var reviewer = ActivatorUtilities.CreateInstance<TelegramRecurringAgendaAudience>(scope.ServiceProvider);
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;

        var group = await reviewer.ReviewAsync(f.FamilyId, f.ManagerId, CancellationToken.None);
        Assert.NotNull(group);
        Assert.Equal(pairing.ChatTitle, group.Conversation);
        Assert.Single(group.Recipients);
        Assert.Null(await reviewer.ReviewAsync(f.FamilyId, f.MemberId, CancellationToken.None));

        await f.WithdrawReadingAsync();
        Assert.Null(await reviewer.ReviewAsync(f.FamilyId, f.ManagerId, CancellationToken.None));
        Assert.Empty(f.Messages.Sent);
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

    internal static Task ConnectAsync(TelegramDatabaseFixture f, Guid member, DateOnly day,
        params (string Title, string Sensitivity, int? Hour)[] entries) =>
        ConnectAsync(f, member, day, ExternalCalendarProvider.Microsoft, entries);

    private static async Task ConnectAsync(TelegramDatabaseFixture f, Guid member, DateOnly day, ExternalCalendarProvider provider,
        params (string Title, string Sensitivity, int? Hour)[] entries)
    {
        var now = f.Clock.Now.UtcDateTime;
        await using var db = f.Open();
        var connection = ExternalCalendarConnection.Connect(ExternalCalendarConnectionId.New(), FamilyId.From(f.FamilyId), MemberId.From(member),
            provider, Guid.NewGuid().ToString(), "calendar@fixture.invalid", null, null, now);
        connection.AddOrUpdateFeed("synthetic-feed", "Calendar", true, true, now);
        connection.Feeds.Single().SetHouseholdVisibility(true, now);
        db.ExternalCalendarConnections.Add(connection);
        foreach (var (title, sensitivity, hour) in entries)
        {
            var start = day.ToDateTime(new(hour ?? 0, 0), DateTimeKind.Utc);
            db.CalendarContext.Set<ExternalCalendarEntry>().Add(new()
            {
                Id = Guid.NewGuid(), ConnectionId = connection.Id.Value, FeedId = connection.Feeds.Single().Id,
                Provider = provider == ExternalCalendarProvider.Google ? "google" : "microsoft",
                ExternalEventId = title, Title = title, ProviderSensitivity = sensitivity,
                IsAllDay = hour is null, StartsAtUtc = start, EndsAtUtc = hour is null ? start.AddDays(1) : start.AddHours(1),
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
