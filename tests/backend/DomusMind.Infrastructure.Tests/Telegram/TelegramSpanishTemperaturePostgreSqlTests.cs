using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramHomeReadPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramSpanishTemperaturePostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task A_spanish_temperature_question_reads_each_named_room_in_the_named_home_without_inference()
    {
        var planner = new RecordedHomePlanner();
        var (f, h) = await StartAsync(planner: planner);
        await using var disposable = f;
        await AddSpanishHomeAsync(f);

        var text = await AskAsync(f, h, "@fixture_bot ¿Qué temperatura hace en el salón y en la habitación azul de Casa Sierra?", 230);

        Assert.Contains("DomusMind · Hogar", text);
        Assert.Contains("Salón · temperatura: 19 °C", text);
        Assert.Contains("Habitación azul · temperatura: 22 °C", text);
        Assert.Contains("Casa: Casa Sierra", text);
        Assert.Contains("sensor.salon", text);
        Assert.Contains("sensor.habitacion_azul", text);
        Assert.Contains("hace 5 minutos", text);
        Assert.DoesNotContain("Mis cosas", text);
        Assert.Equal(2, f.Home!.Reads);
        Assert.Empty(planner.Inputs);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task An_unspecified_group_of_rooms_needs_names_and_does_not_read_other_rooms()
    {
        var (f, h) = await StartAsync();
        await using var disposable = f;
        await AddSpanishHomeAsync(f);

        var text = await AskAsync(f, h, "@fixture_bot qué temperatura hace en el salón y en las habitaciones de Casa Sierra", 231);

        Assert.Contains("Salón · temperatura: 19 °C", text);
        Assert.Contains("Indica qué habitaciones", text);
        Assert.DoesNotContain("sensor.habitacion_azul", text);
        Assert.Equal(1, f.Home!.Reads);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task A_temperature_follow_up_without_a_room_prompts_for_details_instead_of_showing_assets()
    {
        var (f, h) = await StartAsync();
        await using var disposable = f;
        await TelegramSharedAgendaPostgreSqlTests.SetHouseholdZone(f);
        await f.Send(await TelegramSharedAgendaPostgreSqlTests.Request(f, publish: false));

        var text = await AskAsync(f, h, "@fixture_bot cómo que no puedes mirar eh la temperatura de una casa", 232);

        Assert.Contains("DomusMind · Hogar", text);
        Assert.Contains("Indica la vivienda y la habitación", text);
        Assert.DoesNotContain("Mis cosas", text);
        Assert.Equal(0, f.Home!.Reads);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task A_named_home_from_another_household_cannot_supply_a_temperature()
    {
        var (f, h) = await StartAsync();
        await using var disposable = f;
        await AddSpanishHomeAsync(f, Guid.NewGuid());

        var text = await AskAsync(f, h, "@fixture_bot qué temperatura hace en el salón de Casa Sierra", 233);

        Assert.Contains("no está disponible", text);
        Assert.DoesNotContain("19 °C", text);
        Assert.DoesNotContain("sensor.salon", text);
        Assert.Equal(0, f.Home!.Reads);
    }

    [TelegramPostgreSqlFact]
    public async Task A_room_restriction_after_production_withholds_the_prepared_multi_room_answer()
    {
        var (f, h) = await StartAsync();
        await using var disposable = f;
        await AddSpanishHomeAsync(f);
        var id = await h.Mention("@fixture_bot qué temperatura hace en el salón y en la habitación azul de Casa Sierra", 234);
        Assert.True(await h.Produce(id));
        Assert.Equal(2, f.Home!.Reads);

        await using (var db = f.OpenOperation())
        {
            var home = await db.HomeAssistantConnections.Include(x => x.Entities).SingleAsync(x => x.Name == "Casa Sierra");
            home.RestrictEntity("sensor.habitacion_azul", true);
            await db.SaveChangesAsync();
        }
        await h.Deliver(id);

        Assert.Empty(f.Messages.Sent);
    }

    private static async Task AddSpanishHomeAsync(TelegramDatabaseFixture f, Guid? family = null)
    {
        var now = f.Clock.GetUtcNow();
        var home = HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "Casa Sierra");
        home.SetConfigured(true);
        home.SetEnabled(true);
        home.ObserveOperation("read-state", "v1", true);
        home.ReviewOperation("read-state", "v1");
        home.ObserveEntities(["sensor.salon", "sensor.habitacion_azul"]);
        home.ClassifyEntity("sensor.salon", "Salón", "temperature", false);
        home.ClassifyEntity("sensor.habitacion_azul", "Habitación azul", "temperature", false);
        home.AssignToFamily(family ?? f.FamilyId);
        home.OpenToFamily(family ?? f.FamilyId, f.ManagerPersonId, now);
        await using var db = f.OpenOperation();
        db.HomeAssistantConnections.Add(home);
        await db.SaveChangesAsync();
        f.Home!.Set("sensor.salon", "19", "°C", now.AddMinutes(-5));
        f.Home.Set("sensor.habitacion_azul", "22", "°C", now.AddMinutes(-5));
    }
}
