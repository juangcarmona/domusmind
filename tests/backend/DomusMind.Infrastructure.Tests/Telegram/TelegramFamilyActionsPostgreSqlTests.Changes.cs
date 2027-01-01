using DomusMind.Agents.Contracts;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramFamilyActionsPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Moving_keeps_people_and_reminders_and_consumes_one_confirmation()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        await SetGroupClockAsync(f, new(h.Day, new TimeOnly(16, 0), TimeSpan.FromHours(1)));
        var plan = Event("Cita con el dentista", EventTime.Moment(h.Day, new(17, 0)), f);
        var participant = (await db.Families.Include(x => x.Members).SingleAsync()).Members.Single(x => x.DisplayName == "Participant");
        plan.AddParticipant(participant.Id);
        plan.AddReminder(120);
        var overlap = Event("Rehearsal", EventTime.Range(h.Day.AddDays(1), new(16, 0), h.Day.AddDays(1), new(18, 0)), f);
        overlap.RemoveParticipant(MemberId.From(f.ManagerPersonId));
        overlap.AddParticipant(participant.Id);
        db.CalendarEvents.Add(overlap);
        db.CalendarEvents.Add(plan);
        await db.SaveCalendarAsync();

        model.UseTool(f, TelegramToolNames.OfferPlan, new
        {
            operation = "move", title = "Dentista", date = h.Day.AddDays(1), sameTime = true
        });
        var question = await Reply(h, "@fixture_bot pasa el dentista a mañana a la misma hora", 710);
        Assert.Contains("17:00", question);
        Assert.Contains("Cita con el dentista", question);
        Assert.Contains("Participant", question);
        Assert.Contains("Rehearsal", question);
        Assert.Equal(h.Day, (await db.CalendarEvents.AsNoTracking().SingleAsync(x => x.Id == plan.Id)).Time.Date);
        var repeat = Press(f, 712, "Sí");
        Assert.Contains("Moví", await ButtonReply(h, 711, "Sí"));
        Assert.Contains("agenda?date=", f.Messages.Keyboards.Last().Buttons.Single().Url);
        await h.Process([repeat]);
        var moved = await db.CalendarEvents.AsNoTracking().SingleAsync(x => x.Id == plan.Id);
        Assert.Equal(h.Day.AddDays(1), moved.Time.Date);
        Assert.Equal(new TimeOnly(17, 0), moved.Time.Time);
        Assert.Equal(120, Assert.Single(moved.ReminderOffsets));
        Assert.Equal([MemberId.From(f.ManagerPersonId), participant.Id], moved.ParticipantIds);
        Assert.Equal(1, await db.EventLog.CountAsync(x => x.EventType == "EventRescheduled"));
    }

    [TelegramPostgreSqlFact]
    public async Task Choosing_a_plan_is_not_confirmation_and_a_changed_plan_needs_a_fresh_decision()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        var first = Event("Dentista", EventTime.Moment(h.Day, new(10, 0)), f);
        var second = Event("Dentista", EventTime.Moment(h.Day, new(17, 0)), f);
        db.CalendarEvents.AddRange(first, second);
        await db.SaveCalendarAsync();

        model.UseTool(f, TelegramToolNames.OfferPlan, new { operation = "cancel", title = "Dentista" });
        Assert.Contains("¿Cuál", await Reply(h, "@fixture_bot cancela el dentista", 720));
        var option = f.Messages.Keyboards.Last().Buttons.First().Text;
        Assert.Contains("10:00", await ButtonReply(h, 721, option));
        Assert.Equal(["Sí", "No"], f.Messages.Keyboards.Last().Buttons.Select(x => x.Text));
        first.Reschedule(EventTime.Moment(h.Day, new(11, 0)));
        await db.SaveCalendarAsync();
        Assert.Contains("11:00", await ButtonReply(h, 722, "Sí"));
        Assert.All(await db.CalendarEvents.AsNoTracking().ToListAsync(), x => Assert.Equal("Scheduled", x.Status.ToString()));
        var reply = ClockReply(f, 723, f.Messages.Keyboards.Last().MessageId, text: "Sí");
        var decision = await Accept(h, reply, 723);
        Assert.True(await h.Produce(decision));
        await h.Deliver(decision);
        Assert.Equal("Cancelled", (await db.CalendarEvents.AsNoTracking().SingleAsync(x => x.Id == first.Id)).Status.ToString());
        Assert.Equal("Scheduled", (await db.CalendarEvents.AsNoTracking().SingleAsync(x => x.Id == second.Id)).Status.ToString());
    }

    [TelegramPostgreSqlFact]
    public async Task Declining_a_cancellation_leaves_the_plan_active()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        db.CalendarEvents.Add(Event("Dentista", EventTime.Moment(h.Day, new(17, 0)), f));
        await db.SaveCalendarAsync();
        model.UseTool(f, TelegramToolNames.OfferPlan, new { operation = "cancel", title = "Dentista" });
        Assert.Contains("¿Seguro", await Reply(h, "@fixture_bot cancela el dentista", 740));
        var repeat = Press(f, 742, "Sí");
        await ButtonReply(h, 741, "No");
        await h.Process([repeat]);
        Assert.Equal("Scheduled", (await db.CalendarEvents.AsNoTracking().SingleAsync()).Status.ToString());
    }

    [TelegramPostgreSqlFact]
    public Task A_child_cannot_cancel_a_plan_created_by_an_adult_for_the_child() => ChildCancellationAsync(own: false);

    [TelegramPostgreSqlFact]
    public Task A_child_can_cancel_a_plan_created_for_themselves() => ChildCancellationAsync(own: true);

    [TelegramPostgreSqlFact]
    public Task A_child_cannot_cancel_a_plan_after_an_adult_adds_another_participant() =>
        ChildCancellationAsync(own: true, shared: true);

    private static async Task ChildCancellationAsync(bool own, bool shared = false)
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        var family = await db.Families.Include(x => x.Members).SingleAsync();
        var child = family.Members.Single(x => x.DisplayName == "Participant");
        family.UpdateMember(child.Id, child.Name, MemberRole.Child, false, null, f.Clock.Now.UtcDateTime);
        await db.SaveFamiliesAsync();
        var plan = CalendarEvent.Create(CalendarEventId.New(), FamilyId.From(f.FamilyId),
            EventTitle.Create("Dentista"), null, EventTime.Moment(h.Day, new(17, 0)), HexColor.From("#AABBCC"),
            null, f.Clock.Now.UtcDateTime, own ? child.Id : MemberId.From(f.ManagerPersonId));
        plan.AddParticipant(child.Id);
        if (shared) plan.AddParticipant(MemberId.From(f.ManagerPersonId));
        db.CalendarEvents.Add(plan);
        await db.SaveCalendarAsync();

        model.UseTool(f, TelegramToolNames.OfferPlan, new { operation = "cancel", title = "Dentista" });
        var id = await Accept(h, TelegramIngressPrivacyTests.Update("@fixture_bot cancela el dentista",
            new[] { new { type = "mention", offset = 0, length = 12 } },
            updateId: 730, sent: f.Clock.Now.UtcDateTime, sender: TelegramDatabaseFixture.HumanId + 1), 730);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        if (!own || shared)
        {
            Assert.Contains("adulta", f.Messages.Sent.Last().Text);
            Assert.Empty(f.Messages.Keyboards);
            return;
        }
        var confirmation = Press(f, 731, "Sí", sender: TelegramDatabaseFixture.HumanId + 1);
        var decision = await Accept(h, confirmation, 731);
        Assert.True(await h.Produce(decision));
        await h.Deliver(decision);
        Assert.Equal("Cancelled", (await db.CalendarEvents.AsNoTracking().SingleAsync()).Status.ToString());
    }
}
