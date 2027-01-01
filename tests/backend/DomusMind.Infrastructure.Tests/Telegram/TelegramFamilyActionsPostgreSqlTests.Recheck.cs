using DomusMind.Agents.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramFamilyActionsPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Recheck_Two_night_changes_publish_the_final_cancellation_once()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await SetGroupClockAsync(f, new(h.Day, new TimeOnly(23, 0), TimeSpan.FromHours(1)));
        await using var db = f.Open();
        var plan = Event("Dentista", EventTime.Moment(h.Day.AddDays(1), new(17, 0)), f);
        plan.RemoveParticipant(MemberId.From(f.ManagerPersonId));
        plan.AddParticipant((await db.Families.Include(x => x.Members).SingleAsync()).Members.Single(x => x.DisplayName == "Participant").Id);
        db.CalendarEvents.Add(plan);
        await db.SaveCalendarAsync();
        model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Dentista", operation = "move", date = h.Day.AddDays(2), sameTime = true });
        await Reply(h, "@fixture_bot pasa el dentista a pasado mañana a la misma hora", 900);
        await ButtonReply(h, 901, "Sí");
        model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Dentista", operation = "cancel" });
        await Reply(h, "@fixture_bot cancela el dentista", 902);
        await ButtonReply(h, 903, "Sí");
        var count = f.Messages.Sent.Count;
        await SetGroupClockAsync(f, f.Clock.Now.AddHours(9));
        await SweepAsync(f);
        await SweepAsync(f);
        Assert.Contains("Cancelé", Assert.Single(f.Messages.Sent.Skip(count)).Text);
    }

    [TelegramPostgreSqlFact]
    public Task Recheck_Correcting_a_move_retires_the_first_button() => CorrectMoveAsync(withReference: true);

    [TelegramPostgreSqlFact]
    public Task Recheck_A_direct_correction_without_a_tool_reference_retires_the_first_button() => CorrectMoveAsync(withReference: false);

    private static async Task CorrectMoveAsync(bool withReference)
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        db.CalendarEvents.Add(Event("Dentista", EventTime.Moment(h.Day, new(17, 0)), f));
        await db.SaveCalendarAsync();
        model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Dentista", operation = "move", date = h.Day.AddDays(4), sameTime = true });
        await Reply(h, "@fixture_bot pasa el dentista al viernes a la misma hora", 910);
        var old = Press(f, 912, "Sí");
        var origin = await db.Set<TelegramShoppingProposal>().Select(x => x.OriginExecutionId).SingleAsync();
        model.UseTool(f, TelegramToolNames.OfferPlan, new
        {
            title = "Dentista", operation = "move", date = h.Day.AddDays(5), sameTime = true,
            replacesPendingPlan = withReference ? origin : (Guid?)null
        });
        var reply = await Accept(h, ClockReply(f, 911, f.Messages.Keyboards.Last().MessageId, text: "Mejor al sábado"), 911);
        Assert.True(await h.Produce(reply));
        await h.Deliver(reply);
        await h.Process([old]);
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(x => x.UpdateId == 912));
        await ButtonReply(h, 913, "Sí");
        Assert.Equal(h.Day.AddDays(5), (await db.CalendarEvents.AsNoTracking().SingleAsync()).Time.Date);
    }

    [TelegramPostgreSqlFact]
    public async Task Recheck_A_start_inside_the_interval_conflicts_without_an_invented_end()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        var day = h.Day.AddDays(1);
        db.CalendarEvents.AddRange(Event("Ensayo", EventTime.Range(h.Day, new(16, 0), h.Day, new(18, 0)), f),
            Event("Dentista", EventTime.Moment(day, new(17, 0)), f), Event("Fin", EventTime.Moment(day, new(18, 0)), f));
        await db.SaveCalendarAsync();
        model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Ensayo", operation = "move", date = day, sameTime = true });
        var question = await Reply(h, "@fixture_bot mueve el ensayo a mañana a la misma hora", 920);
        Assert.Contains("Dentista", question);
        Assert.Contains("17:00", question);
        Assert.DoesNotContain("Fin", question);
    }

    [TelegramPostgreSqlFact]
    public async Task Recheck_A_new_conflict_requires_a_fresh_decision()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        var day = h.Day.AddDays(1);
        var plan = Event("Dentista", EventTime.Moment(h.Day, new(17, 0)), f);
        db.CalendarEvents.Add(plan);
        await db.SaveCalendarAsync();
        model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Dentista", operation = "move", date = day, sameTime = true });
        await Reply(h, "@fixture_bot mueve el dentista a mañana a la misma hora", 930);
        db.CalendarEvents.Add(Event("Reunión", EventTime.Range(day, new(16, 0), day, new(18, 0)), f));
        await db.SaveCalendarAsync();
        Assert.Contains("Reunión", await ButtonReply(h, 931, "Sí"));
        Assert.Equal(h.Day, (await db.CalendarEvents.AsNoTracking().SingleAsync(x => x.Id == plan.Id)).Time.Date);
        await ButtonReply(h, 932, "Sí");
        Assert.Equal(day, (await db.CalendarEvents.AsNoTracking().SingleAsync(x => x.Id == plan.Id)).Time.Date);
    }

    [TelegramPostgreSqlFact]
    public async Task Recheck_An_end_time_reply_keeps_the_chosen_plan()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await ShoppingScenario.CreateAsync(configure: services =>
        {
            model.Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
            services.AddScoped<TelegramConversationMemory>();
        }, inference: true, readCapabilities: ["Agenda", "Lists"]);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        var first = Event("Ensayo", EventTime.Range(h.Day, new(16, 0), h.Day, new(17, 0)), f);
        var second = Event("Ensayo", EventTime.Range(h.Day, new(17, 0), h.Day, new(18, 0)), f);
        db.CalendarEvents.AddRange(first, second);
        await db.SaveCalendarAsync();
        var day = h.Day.AddDays(1);
        model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Ensayo", operation = "move", date = day, time = new TimeOnly(19, 0) });
        await Reply(h, "@fixture_bot mueve el ensayo a mañana a las 19:00", 940);
        var choice = f.Messages.Keyboards.Last().Buttons[1].Text;
        Assert.Contains("termina", await ButtonReply(h, 941, choice));
        var question = f.Messages.Keyboards.Last();
        Assert.Contains(question.Buttons, b => b.Url?.Contains("agenda?date=") == true);
        model.UseTool(f, TelegramToolNames.OfferPlan, new
        {
            title = "Ensayo", operation = "move", date = day, time = new TimeOnly(19, 0), endDate = day, endTime = new TimeOnly(20, 0)
        });
        var prompt = await db.Set<TelegramShoppingProposal>().Where(x => x.DecisionExecutionId == null)
            .Select(x => x.OriginExecutionId).SingleAsync();
        var complete = model.Script!;
        model.Script = (input, ct) =>
        {
            var turn = Assert.Single(input.RecentExchange!, x => x.RepliedTo);
            Assert.Equal(prompt, turn.PendingPlanReference);
            Assert.Contains("termina", turn.Answer);
            return complete(input, ct);
        };
        var answer = await Accept(h, ClockReply(f, 942, question.MessageId, text: "A las 20:00"), 942);
        Assert.True(await h.Produce(answer));
        await h.Deliver(answer);
        Assert.Contains("20:00", f.Messages.Sent.Last().Text);
        Assert.Contains("17:00", f.Messages.Sent.Last().Text);
        Assert.Equal(h.Day, (await db.CalendarEvents.AsNoTracking().SingleAsync(x => x.Id == second.Id)).Time.Date);
        await ButtonReply(h, 943, "Sí");
        Assert.Equal(h.Day, (await db.CalendarEvents.AsNoTracking().SingleAsync(x => x.Id == first.Id)).Time.Date);
        Assert.Equal(new TimeOnly(20, 0), (await db.CalendarEvents.AsNoTracking().SingleAsync(x => x.Id == second.Id)).Time.EndTime);
    }

    [TelegramPostgreSqlFact]
    public async Task Recheck_An_expired_confirmation_is_explained_in_French()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        var home = await db.Families.SingleAsync();
        home.UpdateSettings(home.Name, "fr", home.FirstDayOfWeek, home.DateFormatPreference, f.Clock.Now.UtcDateTime, "Europe/Madrid");
        await db.SaveFamiliesAsync();
        db.CalendarEvents.Add(Event("Dentiste", EventTime.Moment(h.Day, new(17, 0)), f));
        await db.SaveCalendarAsync();
        model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Dentiste", operation = "cancel" });
        await Reply(h, "@fixture_bot annule le dentiste", 950);
        await SetGroupClockAsync(f, f.Clock.Now.AddMinutes(11));
        Assert.Contains("expiré", await ButtonReply(h, 951, "Oui"));
        Assert.Equal("Scheduled", (await db.CalendarEvents.AsNoTracking().SingleAsync()).Status.ToString());
    }
}
