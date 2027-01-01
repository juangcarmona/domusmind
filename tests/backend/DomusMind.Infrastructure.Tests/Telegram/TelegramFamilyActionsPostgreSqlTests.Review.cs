using DomusMind.Agents.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramFamilyActionsPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public Task Review_Disclosure_two_requires_fresh_consent() => CheckDisclosureAsync(2);

    [TelegramPostgreSqlFact]
    public Task Review_Disclosure_three_requires_fresh_consent() => CheckDisclosureAsync(3);

    private static async Task CheckDisclosureAsync(int revision)
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        await db.Set<TelegramPairingRecord>().ExecuteUpdateAsync(set => set.SetProperty(x => x.FamilyActionDisclosureRevision, revision));
        var plan = Event("Dentista", EventTime.Moment(h.Day, new(17, 0)), f);
        plan.AddParticipant((await db.Families.Include(x => x.Members).SingleAsync()).Members.Single(x => x.DisplayName == "Participant").Id);
        db.CalendarEvents.Add(plan);
        await db.SaveCalendarAsync();
        model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Dentista", operation = "cancel" });
        var other = await Accept(h, TelegramIngressPrivacyTests.Update("@fixture_bot cancela el dentista",
            new[] { new { type = "mention", offset = 0, length = 12 } }, updateId: 799,
            sent: f.Clock.Now.UtcDateTime, sender: TelegramDatabaseFixture.HumanId + 1), 799);
        Assert.True(await h.Produce(other));
        await h.Deliver(other);
        Assert.Contains("gestora", f.Messages.Sent.Last().Text);
        Assert.Empty(f.Messages.Keyboards);
        Assert.Equal("Scheduled", (await db.CalendarEvents.AsNoTracking().SingleAsync()).Status.ToString());
        var question = await Reply(h, "@fixture_bot cancela el dentista", 800);
        Assert.Contains("mover o cancelar", question);
        await ButtonReply(h, 801, "Sí, activar y confirmar");
        Assert.Equal("Cancelled", (await db.CalendarEvents.AsNoTracking().SingleAsync()).Status.ToString());
        Assert.True((await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync()).FamilyActionDisclosureRevision > 3);
    }

    [TelegramPostgreSqlFact]
    public Task Review_Quiet_hours_defer_the_move_for_another_member() => CheckQuietHoursAsync(cancel: false);

    [TelegramPostgreSqlFact]
    public Task Review_Quiet_hours_defer_the_cancellation_for_another_member() => CheckQuietHoursAsync(cancel: true);

    private static async Task CheckQuietHoursAsync(bool cancel)
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        await SetGroupClockAsync(f, new(h.Day, new TimeOnly(23, 0), TimeSpan.FromHours(1)));
        var plan = Event("Dentista", EventTime.Moment(h.Day.AddDays(1), new(17, 0)), f);
        plan.RemoveParticipant(MemberId.From(f.ManagerPersonId));
        plan.AddParticipant((await db.Families.Include(x => x.Members).SingleAsync()).Members.Single(x => x.DisplayName == "Participant").Id);
        db.CalendarEvents.Add(plan);
        await db.SaveCalendarAsync();
        if (cancel)
            model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Dentista", operation = "cancel" });
        else
            model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Dentista", operation = "move", date = h.Day.AddDays(2), sameTime = true });
        var question = await Reply(h, cancel ? "@fixture_bot cancela el dentista" : "@fixture_bot pasa el dentista a pasado mañana a la misma hora", 810);
        var receipt = await ButtonReply(h, 811, "Sí");
        Assert.DoesNotContain("Participant", receipt);
        Assert.DoesNotContain("Dentista", receipt);
        Assert.Contains("silencio", question);
        await SweepAsync(f);
        var count = f.Messages.Sent.Count;
        await SetGroupClockAsync(f, f.Clock.Now.AddHours(9));
        await SweepAsync(f);
        await SweepAsync(f);
        Assert.Equal(count + 1, f.Messages.Sent.Count);
        Assert.Contains("Participant", f.Messages.Sent.Last().Text);
        Assert.Contains("Dentista", f.Messages.Sent.Last().Text);
        Assert.Contains(cancel ? "Cancelé" : "Moví", f.Messages.Sent.Last().Text);
        var date = cancel ? plan.Time.Date : h.Day.AddDays(1);
        Assert.EndsWith($"/agenda?date={date:yyyy-MM-dd}", Assert.Single(f.Messages.Keyboards.Last().Buttons).Url);
    }

    [TelegramPostgreSqlFact]
    public async Task Review_The_whole_interval_and_household_commitments_are_checked()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        var day = h.Day.AddDays(1);
        var shared = Event("Dinner", EventTime.Range(day, new(16, 0), day, new(18, 0)), f);
        shared.RemoveParticipant(MemberId.From(f.ManagerPersonId));
        db.CalendarEvents.AddRange(shared, Event("Practice", EventTime.Range(h.Day, new(17, 0), h.Day, new(19, 0)), f),
            Event("Dentist", EventTime.Range(day, new(18, 0), day, new(18, 30)), f));
        await db.SaveCalendarAsync();
        model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Practice", operation = "move", date = day, sameTime = true });
        var question = await Reply(h, "@fixture_bot pasa el entrenamiento a mañana a la misma hora", 820);
        Assert.Contains("Dentist", question);
        Assert.Contains("Dinner", question);
    }

    [TelegramPostgreSqlFact]
    public async Task Review_A_move_past_the_due_time_sends_one_late_reminder()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        await SetGroupClockAsync(f, new(h.Day, new TimeOnly(16, 0), TimeSpan.FromHours(1)));
        var plan = Event("Dentista", EventTime.Moment(h.Day, new(20, 0)), f);
        plan.AddReminder(120);
        db.CalendarEvents.Add(plan);
        await db.SaveCalendarAsync();
        await SweepAsync(f);
        model.UseTool(f, TelegramToolNames.OfferPlan, new { title = "Dentista", operation = "move", date = h.Day, time = new TimeOnly(17, 0) });
        await Reply(h, "@fixture_bot adelanta el dentista a las 17:00", 830);
        await ButtonReply(h, 831, "Sí");
        var count = f.Messages.Sent.Count;
        await SweepAsync(f);
        await SweepAsync(f);
        Assert.Equal(count + 1, f.Messages.Sent.Count);
        Assert.Contains("llega tarde", f.Messages.Sent.Last().Text);
        Assert.Contains("17:00", f.Messages.Sent.Last().Text);
    }

    [TelegramPostgreSqlFact]
    public async Task Review_An_explicit_end_is_shown_and_kept()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        db.CalendarEvents.Add(Event("Ensayo", EventTime.Range(h.Day, new(17, 0), h.Day, new(18, 0)), f));
        await db.SaveCalendarAsync();
        var date = h.Day.AddDays(1);
        model.UseTool(f, TelegramToolNames.OfferPlan, new
        {
            title = "Ensayo", operation = "move", date, time = new TimeOnly(19, 0), endDate = date, endTime = new TimeOnly(20, 0)
        });
        var question = await Reply(h, "@fixture_bot pasa el ensayo a mañana de 19:00 a 20:00", 840);
        Assert.Contains("20:00", question);
        await ButtonReply(h, 841, "Sí");
        var plan = await db.CalendarEvents.AsNoTracking().SingleAsync();
        Assert.Equal(date, plan.Time.EndDate);
        Assert.Equal(new TimeOnly(20, 0), plan.Time.EndTime);
    }

    [Theory]
    [InlineData("en", "Yes", "No")]
    [InlineData("es", "Sí", "No")]
    [InlineData("fr", "Oui", "Non")]
    [InlineData("de", "Ja", "Nein")]
    [InlineData("it", "Sì", "No")]
    [InlineData("ja", "はい", "いいえ")]
    [InlineData("zh", "是", "否")]
    public void Plan_decisions_use_the_household_language(string language, string yes, string no)
    {
        var words = PlanText.In(language);
        Assert.Equal(yes, words.Yes);
        Assert.Equal(no, words.No);
        Assert.Equal("accept", words.Decision(yes));
        Assert.Equal("cancel", words.Decision(no));
        Assert.Null(words.Decision("accept"));
    }

    [TelegramPostgreSqlFact]
    public async Task Review_French_question_and_direct_reply_confirm_the_plan()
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
        Assert.Contains("annuler", await Reply(h, "@fixture_bot annule le dentiste", 850));
        var keyboard = f.Messages.Keyboards.Last();
        Assert.Equal(["Oui", "Non"], keyboard.Buttons.Select(x => x.Text));
        var decision = await Accept(h, ClockReply(f, 851, keyboard.MessageId, text: "Oui"), 851);
        Assert.True(await h.Produce(decision));
        await h.Deliver(decision);
        Assert.Equal("Cancelled", (await db.CalendarEvents.AsNoTracking().SingleAsync()).Status.ToString());
    }

    private static async Task SetGroupClockAsync(TelegramDatabaseFixture f, DateTimeOffset instant)
    {
        f.Clock.Now = instant;
        await using var db = f.Open();
        await db.Set<TelegramStreamRecord>().ExecuteUpdateAsync(set => set
            .SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60))
            .SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime));
    }

    private static async Task SweepAsync(TelegramDatabaseFixture f)
    {
        await using var scope = f.Services.CreateAsyncScope();
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        await scope.ServiceProvider.GetRequiredService<TelegramReminders>().RunAsync(pairing.Id, default);
    }
}
