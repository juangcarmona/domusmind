using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Family.GetWeeklyGrid;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

// Household: Manager and Participant are linked adults, Vera is a child. Today is Monday 14 December 2026.
public sealed class TelegramCompleteDayPostgreSqlTests
{
    private const string WorkTitle = "WORK-MEETING-TITLE", GymTitle = "GYM-CLASS-TITLE", OtherTitle = "PARTICIPANT-PRIVATE-TITLE";
    private const long ParticipantHuman = TelegramDatabaseFixture.HumanId + 7;

    [TelegramPostgreSqlFact]
    public async Task The_owner_gets_every_calendar_and_everybody_else_only_busy_time()
    {
        await using var home = await Home.CreateAsync();
        await home.ConnectAsync(home.Manager, "work", (WorkTitle, "2026-12-14T08:00:00Z", "2026-12-14T10:00:00Z"));
        await home.ConnectAsync(home.Manager, "gym", (GymTitle, "2026-12-14T18:00:00Z", "2026-12-14T19:00:00Z"));
        await home.ConnectAsync(home.Participant, "other", (OtherTitle, "2026-12-14T11:00:00Z", "2026-12-14T12:00:00Z"));

        var own = await home.AskAsync("¿Qué tengo hoy?");
        Assert.Contains($"09:00–11:00 · {WorkTitle}", own); Assert.Contains($"19:00–20:00 · {GymTitle}", own);
        Assert.Contains("Todo el grupo puede leer esta respuesta", own);
        Assert.DoesNotContain(OtherTitle, own); Assert.DoesNotContain("Puede faltar algo", own);
        Assert.StartsWith("DomusMind: ", own);

        // The rule covers the owner too when the question is about the household, and it does not depend on earlier answers.
        foreach (var (question, sender) in new[] { ("¿Qué toca hoy?", TelegramDatabaseFixture.HumanId), ("¿Qué toca hoy?", ParticipantHuman),
            ("¿Qué tiene Manager hoy?", ParticipantHuman), ("¿Qué toca hoy, por persona?", ParticipantHuman), ("¿Qué hay esta semana?", ParticipantHuman) })
        {
            var answer = await home.AskAsync(question, sender);
            Assert.Contains("09:00–11:00 · Ocupado (Calendario personal)", answer);
            Assert.Contains("19:00–20:00 · Ocupado (Calendario personal)", answer);
            Assert.DoesNotContain("-TITLE", answer); Assert.DoesNotContain("fixture.invalid", answer.Split("Abrir Agenda")[0]);
        }
        var household = await home.AskAsync("¿Qué toca hoy?");
        Assert.Contains("12:00–13:00 · Ocupado (Calendario personal) · Participant", household);
        var other = await home.AskAsync("¿Qué tengo hoy?", ParticipantHuman);
        Assert.Contains(OtherTitle, other); Assert.DoesNotContain(WorkTitle, other); Assert.DoesNotContain(GymTitle, other);
        Assert.Equal(0, home.AssistantCalls);
    }

    [TelegramPostgreSqlFact]
    public async Task A_calendar_that_is_not_up_to_date_is_named_and_its_owner_is_not_called_free()
    {
        await using var home = await Home.CreateAsync();
        await home.ConnectAsync(home.Manager, "expired", synced: false);

        Assert.Contains("no he podido leer al día el calendario personal de Manager", await home.AskAsync("¿Qué toca hoy?"));
        var people = await home.AskAsync("¿Quién está libre mañana?");
        Assert.Contains("Manager\n• Nada apuntado en DomusMind", people); Assert.Contains("Participant\n• Libre", people);

        await using var fresh = await Home.CreateAsync();
        await fresh.ConnectAsync(fresh.Manager, "current");
        Assert.DoesNotContain("Puede faltar algo", await fresh.AskAsync("¿Qué toca hoy?"));
        Assert.Contains("Puede faltar algo", await fresh.AskAsync("¿Qué toca el 14 de junio?"));
    }

    [TelegramPostgreSqlFact]
    public async Task Calendar_days_follow_the_household_clock_and_skip_cancelled_deleted_and_unselected_entries()
    {
        await using var home = await Home.CreateAsync();
        await home.ConnectAsync(home.Manager, "work",
            ("LATE-TODAY", "2026-12-14T22:30:00Z", "2026-12-14T23:00:00Z"), // 23:30 to midnight
            ("EARLY-TOMORROW", "2026-12-14T23:30:00Z", "2026-12-15T00:30:00Z")); // 00:30 on the 15th
        await home.ConnectAsync(home.Manager, "whole-day", allDay: true, entries: ("HOLIDAY", "2026-12-15T00:00:00Z", "2026-12-16T00:00:00Z"));
        await home.ConnectAsync(home.Manager, "cancelled", status: "cancelled", entries: ("CANCELLED", "2026-12-14T09:00:00Z", "2026-12-14T10:00:00Z"));
        await home.ConnectAsync(home.Manager, "deleted", deleted: true, entries: ("DELETED", "2026-12-14T09:00:00Z", "2026-12-14T10:00:00Z"));
        await home.ConnectAsync(home.Manager, "unselected", selected: false, entries: ("UNSELECTED", "2026-12-14T09:00:00Z", "2026-12-14T10:00:00Z"));

        var today = await home.AskAsync("¿Qué tengo hoy?");
        Assert.Contains("LATE-TODAY", today);
        foreach (var absent in new[] { "EARLY-TOMORROW", "HOLIDAY", "CANCELLED", "DELETED", "UNSELECTED" }) Assert.DoesNotContain(absent, today);
        var tomorrow = await home.AskAsync("¿Qué tengo mañana?");
        Assert.Contains("00:30–01:30 · EARLY-TOMORROW", tomorrow); Assert.Contains("Todo el día\n• HOLIDAY", tomorrow);
        Assert.DoesNotContain("LATE-TODAY", tomorrow);
        Assert.DoesNotContain("HOLIDAY", await home.AskAsync("¿Qué tengo el miércoles?"));

        await home.ConnectAsync(home.Manager, "trip", ("TRIP", "2026-12-17T09:00:00Z", "2026-12-18T23:00:00Z")); // until midnight on the 18th
        Assert.Contains("10:00 hasta 2026-12-18 23:59 · TRIP", await home.AskAsync("¿Qué tengo el 17 de diciembre?"));
        Assert.DoesNotContain("TRIP", await home.AskAsync("¿Qué tengo el 19 de diciembre?"));
    }

    [TelegramPostgreSqlFact]
    public async Task Everybody_is_shown_once_and_a_person_gets_their_own_day_with_the_household_plans()
    {
        await using var home = await Home.CreateAsync();
        await home.PlanAsync("Dentista", new TimeOnly(17, 0), home.Vera, home.Participant);
        await home.PlanAsync("Entrega del paquete", new TimeOnly(12, 0));
        await home.SaveAsync(db => db.Tasks.Add(AssignedTask(home, "Preparar la mochila", home.Vera)));

        var day = await home.AskAsync("¿Qué toca hoy?");
        Assert.Contains("17:00 · Dentista (Plan) · Participant, Vera", day); Assert.Contains("Preparar la mochila (Tarea) · Vera", day);

        var vera = await home.AskAsync("¿Qué tiene Vera hoy?");
        Assert.Contains("Agenda de Vera", vera);
        foreach (var expected in new[] { "Dentista", "Entrega del paquete", "Preparar la mochila" }) Assert.Contains(expected, vera);
        var own = await home.AskAsync("¿Qué tengo hoy?");
        Assert.Contains("Entrega del paquete", own); Assert.DoesNotContain("Dentista", own); Assert.DoesNotContain("mochila", own);

        var people = await home.AskAsync("¿Qué toca hoy, por persona?");
        foreach (var name in new[] { "\nManager\n", "\nParticipant\n", "\nVera\n", "\nPara toda la casa\n" })
            Assert.Equal(2, people.Split(name).Length);
        Assert.Contains("Manager\n• Nada propio", people); // the parcel may need anybody
        Assert.Contains("No encuentro a nadie en casa que se llame «lucas»", await home.AskAsync("¿Qué tiene Lucas hoy?"));
    }

    [TelegramPostgreSqlFact]
    public async Task The_answer_has_every_open_entry_of_the_web_agenda()
    {
        await using var home = await Home.CreateAsync();
        await home.PlanAsync("Dentista", new TimeOnly(17, 0), home.Vera);
        await home.PlanAsync("Entrega del paquete", new TimeOnly(12, 0));
        await home.SaveAsync(db =>
        {
            db.CalendarEvents.Add(CalendarEvent.Create(CalendarEventId.New(), home.Family, EventTitle.Create("Viaje"), null,
                EventTime.DayRange(home.Day.AddDays(-1), home.Day.AddDays(2)), HexColor.From("#AABBCC"), home.Now));
            db.Tasks.Add(AssignedTask(home, "Preparar la mochila", home.Vera));
            db.Set<Routine>().Add(Routine.Create(RoutineId.New(), home.Family, RoutineName.Create("Sacar la basura"), RoutineScope.Household,
                RoutineKind.Scheduled, HexColor.From("#AABBCC"), RoutineSchedule.Daily(new TimeOnly(21, 0)), targetMembers: []));
            var list = SharedList.Create(ListId.New(), home.Family, ListName.Create("Casa"), ListKind.Create("general"), null, null, null, home.Now);
            void Item(string name, DateOnly? due, DateTimeOffset? reminder, string? repeat) =>
                list.SetItemTemporal(list.AddItem(ListItemId.New(), ListItemName.Create(name), null, null, home.Now).Id, due, reminder, repeat, home.Now);
            Item("Pagar el recibo", home.Day, null, null);
            Item("Llamar al fontanero", null, DateTimeOffset.Parse("2026-12-14T09:00:00Z"), null);
            Item("Regar las plantas", home.Day.AddDays(-3), null, "Daily"); // its due date has passed and it still repeats
            db.Lists.Add(list);
        });

        var answer = await home.AskAsync("¿Qué toca hoy?");
        var grid = await home.GridAsync();
        var date = home.Day.ToString("yyyy-MM-dd");
        var cells = grid.SharedCells.Concat(grid.Members.SelectMany(member => member.Cells)).Where(cell => cell.Date == date).ToArray();
        var titles = cells.SelectMany(cell => cell.Events.Select(x => x.Title).Concat(cell.Tasks.Select(x => x.Title))
            .Concat(cell.Routines.Select(x => x.Name)).Concat((cell.ListItems ?? []).Where(x => !x.Checked).Select(x => x.Title))).Distinct().ToArray();
        Assert.Superset(new HashSet<string> { "Dentista", "Entrega del paquete", "Viaje", "Preparar la mochila", "Sacar la basura",
            "Pagar el recibo", "Llamar al fontanero", "Regar las plantas" }, titles.ToHashSet());
        // The harness adds private and unknown lists. The group must not see them, although this grid returns them.
        Assert.All(titles.Where(title => !title.Contains("SENTINEL")), title => Assert.Contains(title, answer));
        Assert.DoesNotContain("SENTINEL", answer);

        var week = await home.AskAsync("¿Qué hay esta semana?");
        Assert.Equal(7, week.Split("Sacar la basura").Length - 1); Assert.Equal(7, week.Split("Regar las plantas").Length - 1);
        Assert.Equal(3, week.Split("Viaje").Length - 1);
    }

    [TelegramPostgreSqlFact]
    public async Task A_period_that_does_not_fit_is_cut_and_says_so()
    {
        await using var home = await Home.CreateAsync();
        await home.SaveAsync(db =>
        {
            for (var index = 0; index < 30; index++)
                db.Set<Routine>().Add(Routine.Create(RoutineId.New(), home.Family, RoutineName.Create($"Rutina con un nombre bastante largo {index:00}"),
                    RoutineScope.Household, RoutineKind.Scheduled, HexColor.From("#AABBCC"), RoutineSchedule.Daily(new TimeOnly(8, index)), targetMembers: []));
        });
        var answer = await home.AskAsync("¿Qué hay los próximos 14 días?");
        Assert.Contains("Rutina con un nombre bastante largo 29", answer); Assert.Contains("Vista parcial", answer);
        Assert.DoesNotContain("demasiado extensa", answer);
    }

    [TelegramPostgreSqlFact]
    public async Task The_day_is_the_one_when_the_member_asked()
    {
        await using var home = await Home.CreateAsync("2026-12-14T22:59:50Z"); // 23:59:50 in Madrid
        var id = await home.MentionAsync("¿Qué toca hoy?");
        home.Advance(TimeSpan.FromSeconds(15));
        Assert.Contains("lunes 14 de diciembre", await home.DeliverAsync(id));
    }

    private static HouseholdTask AssignedTask(Home home, string title, Guid person)
    {
        var task = HouseholdTask.Create(TaskId.New(), home.Family, TaskTitle.Create(title), null, TaskSchedule.WithDueDate(home.Day), HexColor.From("#AABBCC"), home.Now);
        task.Assign(MemberId.From(person)); return task;
    }

    private sealed class Home(TelegramDatabaseFixture fixture, TelegramAnswerHarness harness, Guid participant, Guid vera) : IAsyncDisposable
    {
        private long _update = 500;
        public Guid Manager => fixture.ManagerPersonId;
        public Guid Participant => participant;
        public Guid Vera => vera;
        public FamilyId Family => FamilyId.From(fixture.FamilyId);
        public DateOnly Day { get; } = new(2026, 12, 14);
        public DateTime Now => fixture.Clock.Now.UtcDateTime;
        public int AssistantCalls => fixture.Assistant.Calls;

        public static async Task<Home> CreateAsync(string? now = null)
        {
            var f = await TelegramDatabaseFixture.CreateAsync();
            if (now is not null) f.Clock.Now = DateTimeOffset.Parse(now);
            var h = await TelegramAnswerHarness.CreateAsync(f);
            var vera = Guid.NewGuid(); Guid participant;
            await using (var db = f.Open())
            {
                // Only the calendars that each test connects.
                await db.Set<ExternalCalendarEntry>().ExecuteDeleteAsync();
                db.ExternalCalendarConnections.RemoveRange(await db.ExternalCalendarConnections.Include(x => x.Feeds).ToListAsync());
                var family = await db.Families.Include(x => x.Members).SingleAsync(x => x.Id == FamilyId.From(f.FamilyId));
                participant = family.Members.Single(x => x.Id.Value != f.ManagerPersonId).Id.Value;
                family.AddMember(MemberId.From(vera), MemberName.Create("Verónica"), MemberRole.Child, f.Clock.Now.UtcDateTime);
                family.UpdateMemberProfile(MemberId.From(vera), "Vera", null, null, null, null, null, f.Clock.Now.UtcDateTime);
                family.UpdateSettings(family.Name, "es", null, null, f.Clock.Now.UtcDateTime, "Europe/Madrid");
                await db.SaveChangesAsync();
            }
            f.Bot.Count = 3;
            var second = await f.Bind(f.MemberId, ParticipantHuman);
            await using (var db = f.Open())
            {
                var first = await db.Set<TelegramIdentityBindingRecord>().Where(x => x.UserId == f.ManagerId && x.RevokedAtUtc == null).Select(x => x.Id).SingleAsync();
                await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [first, second]));
            }
            var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
            var disclosure = (await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId))).Disclosures.Revision;
            await f.Send(new SaveTelegramSharedAgendaCommand(f.FamilyId, f.ManagerId, new(pairing.Id, pairing.Generation, null, null, disclosure, true, false, "09:00")));
            return new(f, h, participant, vera);
        }

        public async Task ConnectAsync(Guid person, string account, params (string Title, string From, string To)[] entries) =>
            await ConnectAsync(person, account, true, true, false, false, "confirmed", entries);
        public async Task ConnectAsync(Guid person, string account, bool synced = true, bool selected = true, bool allDay = false,
            bool deleted = false, string status = "confirmed", params (string Title, string From, string To)[] entries)
        {
            await SaveAsync(db =>
            {
                var connection = ExternalCalendarConnection.Connect(ExternalCalendarConnectionId.New(), Family, MemberId.From(person),
                    ExternalCalendarProvider.Microsoft, account, account + "@fixture.invalid", null, null, Now);
                connection.AddOrUpdateFeed("feed-" + account, account, true, selected, Now);
                var feed = connection.Feeds.Single();
                if (synced) { feed.RecordSyncWindow(Now.AddDays(-1), Now.AddDays(90), Now); connection.RecordSyncSuccess(entries.Length, 0, 0, Now); }
                else connection.RecordSyncFailure("expired", "expired", true, Now);
                connection.ClearDomainEvents(); db.ExternalCalendarConnections.Add(connection);
                foreach (var entry in entries)
                    db.Set<ExternalCalendarEntry>().Add(new() { Id = Guid.NewGuid(), ConnectionId = connection.Id.Value, FeedId = feed.Id,
                        Provider = "microsoft", ExternalEventId = Guid.NewGuid().ToString(), Title = entry.Title, Location = "PLACE-TITLE",
                        StartsAtUtc = DateTimeOffset.Parse(entry.From).UtcDateTime, EndsAtUtc = DateTimeOffset.Parse(entry.To).UtcDateTime,
                        IsAllDay = allDay, IsDeleted = deleted, Status = status, LastSeenAtUtc = Now, CreatedAtUtc = Now, UpdatedAtUtc = Now });
            });
        }

        public Task PlanAsync(string title, TimeOnly at, params Guid[] people) => SaveAsync(db =>
        {
            var plan = CalendarEvent.Create(CalendarEventId.New(), Family, EventTitle.Create(title), null, EventTime.Moment(Day, at), HexColor.From("#AABBCC"), Now);
            foreach (var person in people) plan.AddParticipant(MemberId.From(person));
            db.CalendarEvents.Add(plan);
        });
        public async Task SaveAsync(Action<DomusMind.Infrastructure.Persistence.DomusMindDbContext> change)
        { await using var db = fixture.Open(); change(db); await db.SaveChangesAsync(); }
        public Task<DomusMind.Contracts.Family.WeeklyGridResponse> GridAsync() => fixture.Query(new GetWeeklyGridQuery(fixture.FamilyId, Day, fixture.ManagerId));
        public void Advance(TimeSpan time) => fixture.Clock.Now += time;

        public async Task<Guid> MentionAsync(string question, long sender = TelegramDatabaseFixture.HumanId)
        {
            var update = _update++;
            await harness.Process([TelegramIngressPrivacyTests.Update("@fixture_bot " + question, new[] { new { type = "mention", offset = 0, length = 12 } },
                updateId: update, sender: sender, sent: Now)]);
            await using var db = fixture.Open();
            return (await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.UpdateId == update)).Id;
        }
        public async Task<string> DeliverAsync(Guid id)
        {
            var before = fixture.Messages.Sent.Count;
            Assert.True(await harness.Produce(id)); await harness.Deliver(id);
            return string.Join("\n", fixture.Messages.Sent.Skip(before).Select(message => message.Text)).ReplaceLineEndings("\n");
        }
        public async Task<string> AskAsync(string question, long sender = TelegramDatabaseFixture.HumanId) => await DeliverAsync(await MentionAsync(question, sender));
        public ValueTask DisposeAsync() => fixture.DisposeAsync();
    }
}
