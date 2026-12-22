using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramSharedAgendaPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Shared_meal_slots_have_the_same_labels_in_the_direct_reply_and_scheduled_summary()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        f.Clock.Now = DateTimeOffset.Parse("2026-12-22T07:55:00Z");
        var h = await TelegramAnswerHarness.CreateAsync(f);
        await SetHouseholdZone(f);
        var job = await f.Send(await Request(f, publish: true));

        var meals = MealPlan.Create(MealPlanId.New(), FamilyId.From(f.FamilyId),
            new DateOnly(2026, 12, 21), true, f.Clock.Now.UtcDateTime);
        var slots = new (MealType Type, string Label, string Title)[]
        {
            (MealType.Breakfast, "Desayuno", "Tostadas"),
            (MealType.MidMorningSnack, "Media mañana", "Manzana"),
            (MealType.Lunch, "Almuerzo", "Sopa"),
            (MealType.AfternoonSnack, "Merienda", "Bocadillo"),
            (MealType.Dinner, "Cena", "Tortilla"),
        };
        foreach (var (type, _, title) in slots)
            meals.UpdateSlot(DomusMind.Domain.MealPlanning.Enums.DayOfWeek.Tuesday,
                type, MealSourceType.FreeText, null, title, null, false, false, f.Clock.Now.UtcDateTime);
        await using var db = f.Open();
        db.Set<MealPlan>().Add(meals);
        await db.SaveChangesAsync();

        var direct = await h.Mention("@fixture_bot ¿Qué hay hoy?");
        Assert.True(await h.Produce(direct));
        await h.Deliver(direct);

        await Tick(f, "2026-12-22T08:00:00Z");
        var scheduled = Assert.IsType<Guid>(await Schedule(f, job.Id));
        Assert.True(await h.Produce(scheduled));
        await h.Deliver(scheduled);

        Assert.Equal(2, f.Messages.Sent.Count);
        Assert.All(f.Messages.Sent, message =>
            Assert.All(slots, slot => Assert.Contains($"• {slot.Label} · {slot.Title} (Plan de comidas)", message.Text)));
    }

    [TelegramPostgreSqlFact]
    public async Task Schedule_preview_uses_the_civil_day_and_quiet_hours_before_any_save()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        f.Clock.Now = new DateTimeOffset(2026, 12, 22, 8, 15, 0, TimeSpan.Zero);
        await TelegramAnswerHarness.CreateAsync(f);
        await SetHouseholdZone(f);

        var today = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId, "09:30"));
        Assert.Equal(new DateTime(2026, 12, 22, 8, 30, 0, DateTimeKind.Utc), today.NextAtUtc);
        var tomorrow = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId, "08:30"));
        Assert.Equal(new DateTime(2026, 12, 23, 7, 30, 0, DateTimeKind.Utc), tomorrow.NextAtUtc);
        var quiet = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId, "07:30"));
        Assert.Null(quiet.NextAtUtc);
        Assert.False(today.Publishing);
        Assert.Null(today.JobId);
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramPublicationJobRecord>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task SharedGrantCoexistsWithTheLegacyJobAndCannotCreateASecondAutomaticSummary()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await TelegramAnswerHarness.CreateAsync(f);
        await SetHouseholdZone(f);
        var read = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        var legacy = await f.Send(new CreateTelegramPublicationCommand(f.FamilyId, f.ManagerId,
            new("Día del Jersey horrible (sintético)", read.Grant!.Id, true, [], "Europe/Madrid", "09:00", "22:00", "08:00")));
        await f.Send(new EnableTelegramPublicationCommand(f.FamilyId, f.ManagerId, legacy.Id,
            new(1, read.Disclosures.Revision, true)));

        var blocked = await Request(f, publish: true);
        var error = await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(blocked));
        Assert.Equal("agenda_publication_already_enabled", error.Code);
        await using var db = f.Open();
        Assert.Equal(1, await db.Set<TelegramReadGrantRecord>().CountAsync());
        Assert.Equal(1, await db.Set<TelegramPublicationJobRecord>().CountAsync());

        var consent = await f.Send(blocked with { Request = blocked.Request with { Publish = false } });
        var snapshot = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.True(snapshot.ConsentCurrent);
        Assert.False(snapshot.Publishing);
        Assert.Equal(legacy.Id, (await f.Query(new GetTelegramPublicationsQuery(f.FamilyId, f.ManagerId)))
            .Jobs.Single(x => !x.IsSharedAgendaSchedule && x.State == "Enabled").Id);
        Assert.Contains("Jersey", snapshot.ExistingPublicationName);
        var legacyGrant = await db.Set<TelegramReadGrantRecord>().SingleAsync(x => x.Id == read.Grant.Id);
        Assert.Equal(read.Grant.ExpiresAtUtc, legacyGrant.ExpiresAtUtc);
        Assert.Null(legacyGrant.RevokedAtUtc);
        Assert.NotEqual(legacy.Id, consent.Id);
    }

    [TelegramPostgreSqlFact]
    public async Task ConcurrentSaveHasOneGrantAndOneScheduleAndAnEditDoesNotReplayAnOccurrence()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var h = await TelegramAnswerHarness.CreateAsync(f);
        await SetHouseholdZone(f);
        var request = await Request(f, publish: true);
        async Task<TelegramMutationResult?> Save()
        {
            try { return await f.Send(request); }
            catch (TelegramOperationException error) when (error.Code is "concurrent_or_conflicting_change" or "configuration_changed") { return null; }
        }

        var attempts = await Task.WhenAll(Save(), Save());
        var first = attempts.First(result => result is not null)!;
        Assert.All(attempts.OfType<TelegramMutationResult>(), result => Assert.Equal(first.Id, result.Id));
        Assert.Equal(first.Id, (await f.Send(request)).Id);
        await using var db = f.Open();
        var issued = await db.Set<TelegramReadGrantRecord>().SingleAsync(x => x.ExpiresAtUtc == null);
        Assert.Equal("[\"Agenda\",\"Lists\",\"Assets\"]", issued.CapabilitiesJson);
        Assert.Equal("[\"*\"]", issued.ResourceIdsJson);
        Assert.False(issued.AllowInference);

        await Tick(f, "2026-12-14T08:00:00Z");
        var execution = (await Schedule(f, first.Id))!.Value;
        Assert.True(await h.Produce(execution));
        f.Messages.Result = new("Uncertain", "transport_unknown");
        await h.Deliver(execution);
        await h.Deliver(execution);
        Assert.Single(f.Messages.Sent);
        var settings = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.Equal("Uncertain", settings.LastState);

        var edit = await Request(f, publish: true, at: "10:00", acknowledge: false);
        var saved = await f.Send(edit);
        Assert.Equal(first.Id, saved.Id);
        await Tick(f, "2026-12-14T09:00:00Z");
        Assert.Null(await Schedule(f, first.Id));
        Assert.Equal(new DateOnly(2026, 12, 14), (await db.Set<TelegramPublicationJobRecord>()
            .AsNoTracking().SingleAsync()).LocalDateFence);
        Assert.Single(await db.Set<TelegramExecutionRecord>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task AudienceDriftRefusesAnAtomicFirstSaveAndRevocationStopsABuiltAnswer()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var h = await TelegramAnswerHarness.CreateAsync(f);
        await SetHouseholdZone(f);
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        var request = await Request(f, publish: false);
        await f.Send(request);
        var id = await h.Mention("@fixture_bot ¿Qué hay hoy?");
        Assert.True(await h.Produce(id));
        var settings = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        await f.Send(new RevokeTelegramSharedAgendaCommand(f.FamilyId, f.ManagerId,
            new(settings.GrantId!.Value, settings.GrantRevision!.Value)));
        await h.Deliver(id);
        Assert.Empty(f.Messages.Sent);

        f.Bot.Count = 3;
        var retry = await Request(f, publish: true);
        Assert.Equal("audience_unverified",
            (await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(retry))).Code);
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramReadGrantRecord>().Where(x => x.RevokedAtUtc == null).ToListAsync());
        Assert.Equal("Paused", (await db.Set<TelegramPublicationJobRecord>().SingleAsync()).State);
    }

    [TelegramPostgreSqlFact]
    public async Task ConsentRemainsCurrentBeyondLegacyExpiryWithoutBastionInference()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var h = await TelegramAnswerHarness.CreateAsync(f);
        await SetHouseholdZone(f);
        await f.Send(await Request(f, publish: false));
        var day = f.Clock.Now.AddDays(40);
        await Tick(f, day.ToString("O"));
        f.Assistant.Unavailable = true;

        var id = await h.Mention("@fixture_bot ¿Qué hay hoy?");
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        Assert.Single(f.Messages.Sent);
        Assert.Equal(0, f.Assistant.Calls);
        Assert.True((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).ConsentCurrent);
    }

    private static async Task SetHouseholdZone(TelegramDatabaseFixture f, string zone = "Europe/Madrid")
    {
        await using var db = f.Open();
        var household = await db.Families.SingleAsync(x => x.Id == DomusMind.Domain.Family.FamilyId.From(f.FamilyId));
        household.UpdateSettings(household.Name, "es", null, null, f.Clock.Now.UtcDateTime, zone);
        await db.SaveChangesAsync();
    }

    private static async Task<SaveTelegramSharedAgendaCommand> Request(TelegramDatabaseFixture f, bool publish,
        string at = "09:00", bool acknowledge = true)
    {
        var current = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        var disclosures = (await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId))).Disclosures;
        return new(f.FamilyId, f.ManagerId, new(pairing.Id, pairing.Generation, current.GrantRevision,
            current.JobRevision, disclosures.Revision, acknowledge, publish, at));
    }

    private static async Task Tick(TelegramDatabaseFixture f, string at)
    {
        f.Clock.Now = DateTimeOffset.Parse(at);
        await using var db = f.Open();
        await db.Set<TelegramStreamRecord>().ExecuteUpdateAsync(setters => setters
            .SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60))
            .SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime));
    }

    private static async Task<Guid?> Schedule(TelegramDatabaseFixture f, Guid id)
    {
        await using var scope = f.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TelegramPublicationScheduler>().ScheduleAsync(id, default);
    }
}
