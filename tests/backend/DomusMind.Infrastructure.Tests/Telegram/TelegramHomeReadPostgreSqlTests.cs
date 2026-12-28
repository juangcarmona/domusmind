using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>
/// Slice 4, Telegram: the home read goes through the same receiver, binding, audience and grant checks as every other
/// Telegram answer, then through the Operation port. Real PostgreSQL, the real answer execution and a simulated Home Assistant.
/// </summary>
public sealed class TelegramHomeReadPostgreSqlTests
{
    internal static async Task<(TelegramDatabaseFixture Fixture, TelegramAnswerHarness Harness)> StartAsync(
        Guid? openedTo = null, bool open = true, bool security = false,
        RecordedHomePlanner? planner = null, bool inference = false)
    {
        var f = await TelegramDatabaseFixture.CreateAsync(withHomes: true, configure: services =>
        {
            if (planner is null) return;
            services.AddNativeTelegramPlanning();
            services.AddSingleton<ITelegramPlanningWork>(planner);
        });
        if (planner is not null) planner.Services = f.Services;
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: inference);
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
    public async Task A_spanish_paraphrase_uses_a_typed_local_read_and_answers_in_the_household_language()
    {
        var planner = new RecordedHomePlanner();
        var (f, h) = await StartAsync(planner: planner, inference: true);
        await using var disposable = f;

        const string question = "@fixture_bot ¿Qué dice el termómetro donde preparamos la cena?";
        var text = await AskAsync(f, h, question, 206);

        var input = Assert.Single(planner.Inputs);
        Assert.Equal(f.FamilyId, input.Scope.HouseholdId);
        Assert.Equal(TelegramPlanningPurpose.HomeRead, input.Scope.Purpose);
        Assert.Equal("es", input.LanguageCode);
        Assert.Equal("home.read", Assert.Single(input.AllowedIntents));
        Assert.Equal(question, input.Text);
        Assert.Contains("Kitchen · temperatura: 21 °C", text);
        Assert.Contains("Fuente: sensor.kitchen_temperature", text);
        Assert.Contains("hace 42 minutos", text);
        Assert.Equal(0, f.Assistant.Calls);

        var agenda = await AskAsync(f, h, "@fixture_bot ¿Qué planes tengo hoy?", 207);
        Assert.Contains("Cita compartida", agenda);
        Assert.Single(planner.Inputs);
    }

    [TelegramPostgreSqlFact]
    public async Task Without_inference_consent_or_with_an_unexpected_model_action_nothing_reaches_the_home()
    {
        const string question = "@fixture_bot ¿Qué dice el termómetro donde preparamos la cena?";
        var forbidden = new RecordedHomePlanner();
        var (direct, directHarness) = await StartAsync(planner: forbidden);
        await using var directFixture = direct;
        await AskAsync(direct, directHarness, question, 208);
        Assert.Empty(forbidden.Inputs);
        Assert.Equal(0, direct.Home!.Reads);

        var invalid = new RecordedHomePlanner
        {
            Reply = """
                {"status":"proposed","kind":"home.read","arguments":{"room":"Kitchen","kind":"temperature","home":null,"action":"turn_on"}}
                """,
        };
        var (on, inferenceHarness) = await StartAsync(planner: invalid, inference: true);
        await using var inferenceFixture = on;
        await AskAsync(on, inferenceHarness, question, 209);
        Assert.Single(invalid.Inputs);
        Assert.Equal(0, on.Home!.Reads);
    }

    internal sealed class RecordedHomePlanner : ITelegramPlanningWork
    {
        public IServiceProvider Services { get; set; } = null!;
        public List<TelegramPlanningInput> Inputs { get; } = [];
        public string Reply { get; init; } =
            """{"status":"proposed","kind":"home.read","arguments":{"room":"Kitchen","kind":"temperature","home":null}}""";

        public async Task<string?> InterpretAsync(TelegramPlanningInput input, CancellationToken cancellationToken)
        {
            await using var scope = Services.CreateAsyncScope();
            var authority = scope.ServiceProvider.GetRequiredService<ITelegramPlanningAuthority>();
            if (await authority.ResolveAsync(input.Scope, cancellationToken) is null) return null;
            Inputs.Add(input);
            return Reply;
        }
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
        Assert.Contains("hace 42 minutos", text);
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

        Assert.Contains("en casa", text);
        Assert.Contains("person.resident", text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_home_that_no_manager_opened_is_not_available_and_the_home_is_never_called()
    {
        var (f, h) = await StartAsync(open: false); await using var _ = f;

        var text = await AskAsync(f, h, "@fixture_bot what is the temperature in the kitchen?", 202);

        Assert.Contains("no está disponible", text);
        Assert.DoesNotContain("21", text);
        Assert.Equal(0, f.Home!.Reads);
    }

    [TelegramPostgreSqlFact]
    public async Task A_home_opened_to_another_household_is_not_available_in_this_group()
    {
        var (f, h) = await StartAsync(openedTo: Guid.NewGuid()); await using var _ = f;

        var text = await AskAsync(f, h, "@fixture_bot what is the temperature in the kitchen?", 203);

        Assert.Contains("no está disponible", text);
        Assert.Equal(0, f.Home!.Reads);
    }

    [TelegramPostgreSqlFact]
    public async Task An_unreachable_home_is_unknown_not_a_value()
    {
        var (f, h) = await StartAsync(); await using var _ = f;
        f.Home!.Unreachable = true;

        var text = await AskAsync(f, h, "@fixture_bot what is the temperature in the kitchen?", 204);

        Assert.Contains("La casa no responde", text);
        Assert.Contains("No se conoce el valor", text);
        Assert.DoesNotContain("21", text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_home_closed_during_final_audience_verification_never_reaches_telegram()
    {
        var (f, h) = await StartAsync();
        await using var disposable = f;
        var id = await h.Mention("@fixture_bot what is the temperature in the kitchen?", 220);
        Assert.True(await h.Produce(id));
        var closedAfterClaim = false;
        f.Bot.DuringCount = async () =>
        {
            await using var executionDb = f.Open();
            var state = await executionDb.Set<TelegramExecutionRecord>().Where(row => row.Id == id)
                .Select(row => row.State).SingleAsync();
            if (state != "Sending") return;
            f.Bot.DuringCount = null;
            await using var homeDb = f.OpenOperation();
            (await homeDb.HomeAssistantConnections.SingleAsync()).CloseToFamily();
            await homeDb.SaveChangesAsync();
            closedAfterClaim = true;
        };

        await h.Deliver(id);

        Assert.True(closedAfterClaim);
        Assert.Empty(f.Messages.Sent);
        Assert.Equal(1, f.Home!.Reads);
        await AssertNoRetryAsync(f, h, id);
    }

    [TelegramPostgreSqlFact]
    public async Task Restoring_access_never_revives_a_read_prepared_under_old_permission()
    {
        var (f, h) = await StartAsync();
        await using var disposable = f;
        const string question = "@fixture_bot what is the temperature in the kitchen?";
        var id = await h.Mention(question, 221);
        Assert.True(await h.Produce(id));
        await using (var db = f.OpenOperation())
        {
            var home = await db.HomeAssistantConnections.Include(x => x.Entities).SingleAsync();
            home.RestrictEntity("sensor.kitchen_temperature", true);
            await db.SaveChangesAsync();
            home.RestrictEntity("sensor.kitchen_temperature", false);
            await db.SaveChangesAsync();
        }

        await h.Deliver(id);

        Assert.Empty(f.Messages.Sent);
        await AssertNoRetryAsync(f, h, id);
        Assert.Contains("21 °C", await AskAsync(f, h, question, 222));
        Assert.Equal(2, f.Home!.Reads);
    }

    [TelegramPostgreSqlFact]
    public async Task An_ambiguous_choice_cannot_reveal_the_name_of_a_home_closed_before_delivery()
    {
        var (f, h) = await StartAsync();
        await using var disposable = f;
        var second = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "Second home");
        second.SetConfigured(true);
        second.SetEnabled(true);
        second.ObserveOperation("read-state", "v1", true);
        second.ReviewOperation("read-state", "v1");
        second.ObserveEntity("sensor.second_temperature");
        second.ClassifyEntity("sensor.second_temperature", "Kitchen", "temperature", false);
        second.AssignToFamily(f.FamilyId);
        second.OpenToFamily(f.FamilyId, f.ManagerPersonId, f.Clock.GetUtcNow());
        await using (var db = f.OpenOperation())
        {
            db.HomeAssistantConnections.Add(second);
            await db.SaveChangesAsync();
        }

        var id = await h.Mention("@fixture_bot what is the temperature in the kitchen?", 223);
        Assert.True(await h.Produce(id));
        await using (var db = f.OpenOperation())
        {
            (await db.HomeAssistantConnections.SingleAsync(home => home.Id == second.Id)).CloseToFamily();
            await db.SaveChangesAsync();
        }

        await h.Deliver(id);

        Assert.Equal(0, f.Home!.Reads);
        await AssertNoRetryAsync(f, h, id);
    }

    private static async Task AssertNoRetryAsync(TelegramDatabaseFixture f, TelegramAnswerHarness h, Guid id)
    {
        await using var db = f.Open();
        var result = await db.Set<TelegramExecutionRecord>().SingleAsync(row => row.Id == id);
        Assert.Equal("Cancelled", result.State);
        Assert.Equal("authorization_revoked", result.Reason);
        Assert.Null(result.ResultCiphertext);
        Assert.All(await db.Set<TelegramDeliveryPartRecord>().Where(part => part.ExecutionId == id).ToListAsync(),
            part => Assert.Equal("Cancelled", part.State));
        await h.Deliver(id);
        Assert.Empty(f.Messages.Sent);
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
