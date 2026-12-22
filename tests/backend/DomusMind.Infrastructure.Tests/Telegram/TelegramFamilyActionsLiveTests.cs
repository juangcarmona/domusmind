using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Infrastructure.Integrations.Herd;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramFamilyActionsPostgreSqlTests;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class HerdFamilyIntentLiveFactAttribute : FactAttribute
{
    public HerdFamilyIntentLiveFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOMUSMIND_HERD_FAMILY_INTENT_EXCHANGE"))
            || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")))
            Skip = "Requires disposable PostgreSQL and an explicitly authorized isolated Herd planner.";
    }
}

public sealed class TelegramFamilyActionsLiveTests
{
    [HerdFamilyIntentLiveFact]
    public async Task Isolated_planner_interprets_exact_requests_and_commits_through_Telegram()
    {
        var exchange = Environment.GetEnvironmentVariable("DOMUSMIND_HERD_FAMILY_INTENT_EXCHANGE")!;
        var registered = Path.Combine(exchange, "registered");
        Assert.False(File.Exists(registered), "Use a fresh private exchange directory.");
        var config = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        await using var wire = new ServiceCollection().AddHerdFamilyIntent(config).BuildServiceProvider();
        var planner = wire.GetRequiredService<ITelegramFamilyActionPlanner>();
        await using var scenario = await ShoppingScenario.CreateAsync(configure: services =>
        {
            services.AddSingleton(planner);
            services.AddScoped<TelegramFamilyActionPlanning>();
        });
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f, approve: false);
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        var staging = Path.Combine(exchange, "requested.pending");
        await using (var request = new FileStream(staging, FileMode.CreateNew, FileAccess.Write))
            await JsonSerializer.SerializeAsync(request, new { householdId = f.FamilyId, audienceId = pairing.Id,
                audienceKind = "telegram-group", operation = "plan-intent" });
        File.Move(staging, Path.Combine(exchange, "requested.json"));
        using var wait = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        while (!File.Exists(registered)) await Task.Delay(TimeSpan.FromSeconds(1), wait.Token);

        var named = await Reply(h, "@fixture_bot crea una lista de la compra para Navidad", 200);
        Assert.Contains("Navidad", named, StringComparison.OrdinalIgnoreCase);
        var repeated = Press(f, 202, "Activar y crear");
        Assert.Contains("He creado", await ButtonReply(h, 201, "Activar y crear"));
        Assert.Contains("/lists/", Assert.Single(f.Messages.Keyboards.Last().Buttons).Url);
        await h.Process([repeated]);

        var misspelled = await Reply(h, "@fixture_bot CVrea una lsita de la comrpa para navbidad", 203);
        Assert.Contains("Navidad", misspelled, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("He creado", await ButtonReply(h, 204, "Crear lista"));
        Assert.Contains("/lists/", Assert.Single(f.Messages.Keyboards.Last().Buttons).Url);

        var explicitPlan = await Reply(h, "@fixture_bot añade ensayo hoy a las20:00 para mí", 205);
        Assert.Contains("20:00", explicitPlan);
        var confirmPlan = f.Messages.Keyboards.Last().Buttons[0].Text;
        await ButtonReply(h, 206, confirmPlan);
        Assert.Contains("/agenda?date=", Assert.Single(f.Messages.Keyboards.Last().Buttons).Url);

        f.Messages.Result = new("Confirmed", "telegram_accepted", 7030);
        var ambiguous = await Reply(h, "@fixture_bot añade que hoy tengo ensayo a las8", 207);
        Assert.Contains("08:00", ambiguous);
        Assert.Contains("20:00", ambiguous);
        await h.Process([ClockReply(f, 208, 7030, TelegramDatabaseFixture.HumanId + 1), ClockReply(f, 209, 7030)]);
        await using var db = f.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 208));
        var resumed = (await db.Set<TelegramExecutionRecord>().SingleAsync(row => row.UpdateId == 209)).Id;
        Assert.True(await h.Produce(resumed));
        await h.Deliver(resumed);
        await ButtonReply(h, 210, f.Messages.Keyboards.Last().Buttons[0].Text);
        Assert.Contains("/agenda?date=", Assert.Single(f.Messages.Keyboards.Last().Buttons).Url);

        var lists = await db.Lists.ToListAsync();
        var plans = await db.CalendarEvents.ToListAsync();
        Assert.Equal(2, lists.Count);
        Assert.All(lists, list => Assert.Contains("Navidad", list.Name.Value, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(2, plans.Count);
        Assert.All(plans, plan =>
        {
            Assert.Contains("ensayo", plan.Title.Value, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(EventTimeKind.Moment, plan.Time.Kind);
            Assert.Equal(new TimeOnly(20, 0), plan.Time.Time);
            Assert.Equal(f.ManagerPersonId, Assert.Single(plan.ParticipantIds).Value);
        });
        await File.WriteAllTextAsync(Path.Combine(exchange, "result.json"), JsonSerializer.Serialize(new
        {
            namedLists = lists.Count, pointPlans = plans.Count, firstUseConfirmation = true, otherActorDenied = true,
        }));
    }
}
