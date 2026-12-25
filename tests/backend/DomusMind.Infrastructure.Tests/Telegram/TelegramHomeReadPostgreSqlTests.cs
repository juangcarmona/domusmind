using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>
/// Slice 4, Telegram: the home read goes through the same receiver, binding, audience and grant checks as every other
/// Telegram answer, then through the Operation port. Real PostgreSQL, the real answer execution and a simulated Home Assistant.
/// </summary>
public sealed class TelegramHomeReadPostgreSqlTests
{
    internal static async Task<(TelegramDatabaseFixture Fixture, TelegramAnswerHarness Harness)> StartAsync(
        Guid? openedTo = null, bool open = true, bool security = false)
    {
        var f = await TelegramDatabaseFixture.CreateAsync(withHomes: true);
        var h = await TelegramAnswerHarness.CreateAsync(f);
        var now = f.Clock.GetUtcNow();
        var home = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "Main house");
        home.SetConfigured(true); home.SetEnabled(true);
        foreach (var operation in new[] { "read-state", "call-service" })
        { home.ObserveOperation(operation, "v1", true); home.ReviewOperation(operation, "v1"); }
        home.ObserveEntities(["sensor.kitchen_temperature", "light.living_room", "cover.garage_door"]);
        home.ClassifyEntity("sensor.kitchen_temperature", "Kitchen", "temperature", false);
        home.ClassifyEntity("light.living_room", "Living room", "light", false);
        home.ClassifyEntity("cover.garage_door", "Garage", "door", true);
        home.AssignToFamily(openedTo ?? f.FamilyId);
        if (open) home.OpenToFamily(openedTo ?? f.FamilyId, f.ManagerPersonId, now);
        await using (var db = f.OpenOperation()) { db.HomeAssistantConnections.Add(home); await db.SaveChangesAsync(); }
        f.Home!.Set("sensor.kitchen_temperature", "21", "°C", now.AddMinutes(-42));
        f.Home.Set("light.living_room", "on", null, now.AddMinutes(-3));
        f.Home.Set("cover.garage_door", "closed", null, now.AddMinutes(-3));
        return (f, h);
    }

    internal static async Task<string> AskAsync(TelegramDatabaseFixture f, TelegramAnswerHarness h, string text, long update)
    {
        var before = f.Messages.Sent.Count;
        var id = await h.Mention(text, update);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        return string.Join("\n", f.Messages.Sent.Skip(before).Select(x => x.Text));
    }

    [TelegramPostgreSqlFact]
    public async Task A_question_in_the_verified_group_is_answered_with_value_unit_home_room_source_and_age_and_no_model_runs()
    {
        var (f, h) = await StartAsync(); await using var _ = f;

        var text = await AskAsync(f, h, "@fixture_bot what is the temperature in the kitchen?", 200);

        Assert.Contains("21 °C", text);
        Assert.Contains("Main house", text);
        Assert.Contains("Kitchen", text);
        Assert.Contains("sensor.kitchen_temperature", text);
        Assert.Contains("42 minutes ago", text);
        Assert.Equal(0, f.Assistant.Calls);
        Assert.All(f.Messages.Sent, x => Assert.Equal(TelegramDatabaseFixture.ChatId, x.ChatId));
    }

    [TelegramPostgreSqlFact]
    public async Task Presence_is_answered_for_the_whole_home()
    {
        var (f, h) = await StartAsync(); await using var _ = f;
        await using (var db = f.OpenOperation())
        {
            var home = await db.HomeAssistantConnections.Include(x => x.Entities).SingleAsync();
            home.ObserveEntities([.. home.Entities.Select(x => x.EntityId), "person.resident"]);
            home.ClassifyEntity("person.resident", "Home", "presence", false);
            await db.SaveChangesAsync();
        }
        f.Home!.Set("person.resident", "home", null, f.Clock.GetUtcNow().AddMinutes(-1));

        var text = await AskAsync(f, h, "@fixture_bot is anyone home?", 201);

        Assert.Contains("home", text);
        Assert.Contains("person.resident", text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_home_that_no_manager_opened_is_not_available_and_the_home_is_never_called()
    {
        var (f, h) = await StartAsync(open: false); await using var _ = f;

        var text = await AskAsync(f, h, "@fixture_bot what is the temperature in the kitchen?", 202);

        Assert.Contains("not available", text);
        Assert.DoesNotContain("21", text);
        Assert.Equal(0, f.Home!.Reads);
    }

    [TelegramPostgreSqlFact]
    public async Task A_home_opened_to_another_household_is_not_available_in_this_group()
    {
        var (f, h) = await StartAsync(openedTo: Guid.NewGuid()); await using var _ = f;

        var text = await AskAsync(f, h, "@fixture_bot what is the temperature in the kitchen?", 203);

        Assert.Contains("not available", text);
        Assert.Equal(0, f.Home!.Reads);
    }

    [TelegramPostgreSqlFact]
    public async Task An_unreachable_home_is_unknown_not_a_value()
    {
        var (f, h) = await StartAsync(); await using var _ = f;
        f.Home!.Unreachable = true;

        var text = await AskAsync(f, h, "@fixture_bot what is the temperature in the kitchen?", 204);

        Assert.Contains("cannot be reached", text);
        Assert.Contains("unknown", text);
        Assert.DoesNotContain("21", text);
    }

    [TelegramPostgreSqlFact]
    public async Task Without_a_verified_audience_the_existing_checks_refuse_before_any_home_read()
    {
        var (f, h) = await StartAsync(); await using var _ = f;
        await using (var db = f.Open())
            await db.Database.ExecuteSqlRawAsync("UPDATE telegram_pairings SET state = 'Paused'");

        const string text = "@fixture_bot what is the temperature in the kitchen?";
        await h.Process([TelegramIngressPrivacyTests.Update(text, new[] { new { type = "mention", offset = 0, length = 12 } },
            updateId: 205, sent: f.Clock.Now.UtcDateTime)]);

        await using var check = f.Open();
        Assert.False(await check.Set<TelegramExecutionRecord>().AnyAsync(x => x.UpdateId == 205));
        Assert.Equal(0, f.Home!.Reads);
    }
}
