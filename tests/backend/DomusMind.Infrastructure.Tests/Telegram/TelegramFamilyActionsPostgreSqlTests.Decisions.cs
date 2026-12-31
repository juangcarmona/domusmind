using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>Who decides about an offered Plan, with what information and until when.</summary>
public sealed partial class TelegramFamilyActionsPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task A_member_sees_the_overlap_in_the_offer_and_may_keep_both_plans()
    {
        await using var scenario = await OfferedRehearsalAsync(withCommitment: true);
        var h = scenario.Answers;
        var f = h.Fixture;
        Assert.Contains("Coincide con «Cena con los vecinos», de 19:30 a 21:00.", f.Messages.Sent.Last().Text);

        var created = await ButtonReply(h, 601, "Añadir Ensayo");

        Assert.Contains("Añadí «Ensayo»", created);
        Assert.DoesNotContain("Coincide", created);
        await using var db = f.Open();
        var plans = await db.CalendarEvents.OrderBy(plan => plan.Time.Time).ToListAsync();
        Assert.Equal(["Cena con los vecinos", "Ensayo"], plans.Select(plan => plan.Title.Value));
        Assert.Equal(EventTime.Range(h.Day, new(19, 30), h.Day, new(21, 0)), plans[0].Time);
        Assert.Equal(new TimeOnly(20, 0), plans[1].Time.Time);
    }

    [TelegramPostgreSqlFact]
    public async Task A_late_confirmation_changes_nothing_and_is_explained_once()
    {
        await using var scenario = await OfferedRehearsalAsync();
        var h = scenario.Answers;
        var f = h.Fixture;
        var late = Press(f, 611, "Añadir Ensayo");
        var again = Press(f, 612, "Añadir Ensayo");
        await using (var renewal = f.Services.CreateAsyncScope())
        {
            var streams = renewal.ServiceProvider.GetRequiredService<TelegramStreamStore>();
            for (var step = 0; step < 21; step++)
            {
                f.Clock.Now = f.Clock.Now.AddSeconds(30);
                Assert.Equal(1, await streams.RenewAsync(TelegramDatabaseFixture.BotId, h.Lease.OwnerId, h.Lease.Epoch, default));
            }
        }

        var id = await Accept(h, late, 611);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);

        Assert.Equal("Esta propuesta ha caducado y no he cambiado nada. Si aún la quieres, pídemela otra vez.", f.Messages.Sent.Last().Text);
        await h.Process([again]);
        await using var db = f.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 612));
        Assert.Empty(await db.CalendarEvents.ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task Another_member_cannot_confirm_or_cancel_and_the_offer_stays_open()
    {
        await using var scenario = await OfferedRehearsalAsync();
        var h = scenario.Answers;
        var f = h.Fixture;

        await h.Process([Press(f, 621, "Añadir Ensayo", sender: TelegramDatabaseFixture.HumanId + 1),
            Press(f, 622, "Cancelar", sender: TelegramDatabaseFixture.HumanId + 1)]);

        await using (var db = f.Open())
        {
            Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId >= 621));
            Assert.Empty(await db.CalendarEvents.ToListAsync());
        }
        Assert.Contains("Añadí «Ensayo»", await ButtonReply(h, 623, "Añadir Ensayo"));
    }

    private static async Task<ShoppingScenario> OfferedRehearsalAsync(bool withCommitment = false)
    {
        var planner = new FixturePlanner(input => new TelegramFamilyIntent.CreateSelfAgendaEvent(
            "Ensayo", input.HouseholdDate!.Value, new(20, 0)));
        var scenario = await ShoppingScenario.CreateAsync(configure: planner.Register, inference: true, readCapabilities: ["Agenda", "Lists"]);
        var f = planner.Fixture = scenario.Answers.Fixture;
        await EnableAgendaActionsAsync(f);
        if (withCommitment)
        {
            await using var db = f.Open();
            db.CalendarEvents.Add(Event("Cena con los vecinos",
                EventTime.Range(scenario.Answers.Day, new(19, 30), scenario.Answers.Day, new(21, 0)), f));
            await db.SaveCalendarAsync();
        }
        await Reply(scenario.Answers, "@fixture_bot tengo ensayo hoy a las ocho de la tarde", 600);
        return scenario;
    }
}
