using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.HouseholdAssets;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramReadAnswerPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task FourPositiveSpanishDirectReadsUseOnlySharedSourcesAndEraseBodiesAfterSameGroupDelivery()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var cases = new[] { ("😀 consulta @fixture_bot agenda de hoy", "Cita compartida"),
            ("@fixture_bot tareas pendientes de hoy", "Tarea compartida"),
            ("@fixture_bot qué hay en las listas", "Pan compartido"),
            ("@fixture_bot quién es responsable de las áreas", "Área compartida") };
        long update = 100;
        foreach (var (question, expected) in cases)
        {
            f.Sql.Readers.Clear(); var id = await h.Mention(question, update++);
            Assert.True(await h.Produce(id));
            await using (var producedDb = f.Open())
            {
                var produced = await producedDb.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == id);
                Assert.Equal("Produced", produced.State); Assert.Null(produced.InputCiphertext); Assert.NotNull(produced.ResultCiphertext);
            }
            await h.Deliver(id);
            var text = string.Join("\n", f.Messages.Sent.Select(x => x.Text));
            Assert.Contains(expected, text); Assert.Contains("Manager · DomusMind · consulta directa", text);
            Assert.DoesNotContain("PRIVATE-", text); Assert.DoesNotContain("UNKNOWN-", text);
            Assert.DoesNotContain("OWNER-ONLY-", text); Assert.DoesNotContain("CROSS-HOUSEHOLD-", text);
            Assert.All(f.Sql.Readers, sql => Assert.DoesNotContain("external_calendar_entries", sql, StringComparison.OrdinalIgnoreCase));
            Assert.All(f.Sql.Readers, sql => Assert.DoesNotContain("chat_messages", sql, StringComparison.OrdinalIgnoreCase));
            await using var db = f.Open(); var row = await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == id);
            Assert.Equal("Confirmed", row.State); Assert.Null(row.InputCiphertext); Assert.Null(row.ResultCiphertext);
            Assert.All(await db.Set<TelegramDeliveryPartRecord>().Where(x => x.ExecutionId == id).ToListAsync(), x => Assert.Equal("Confirmed", x.State));
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT count(*)::integer AS \"Value\" FROM chats.chat_messages").SingleAsync()); Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*)::integer AS \"Value\" FROM inbox.inbox_items").SingleAsync()); Assert.Empty(await db.EventLog.ToListAsync());
        }
        Assert.Equal(0, f.Assistant.Calls);
        Assert.All(f.Messages.Sent, x => { Assert.Equal(TelegramDatabaseFixture.ChatId, x.ChatId); Assert.Equal(20, x.Reply); });
    }

    [TelegramPostgreSqlFact]
    public async Task WhatIsOnTodayRequiresTheRealMentionAndReadsOnlyThePermittedCivilDay()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        f.Clock.Now = DateTimeOffset.Parse("2026-12-21T23:10:00Z");
        var harness = await TelegramAnswerHarness.CreateAsync(f, capabilities: ["Agenda"]);

        var date = new DateOnly(2026, 12, 22);
        var family = FamilyId.From(f.FamilyId);
        var color = HexColor.From("#AABBCC");
        var allowed = CalendarEvent.Create(CalendarEventId.New(), family, EventTitle.Create("Ensayo compartido"),
            null, EventTime.Moment(date, new TimeOnly(9, 0)), color, f.Clock.Now.UtcDateTime);
        var excluded = CalendarEvent.Create(CalendarEventId.New(), family, EventTitle.Create("OUTSIDE-AGENDA-GRANT"),
            null, EventTime.Day(date), color, f.Clock.Now.UtcDateTime);
        var nextDay = CalendarEvent.Create(CalendarEventId.New(), family, EventTitle.Create("OTHER-CIVIL-DAY"),
            null, EventTime.Day(date.AddDays(1)), color, f.Clock.Now.UtcDateTime);
        await using var db = f.Open();
        db.CalendarEvents.AddRange(allowed, excluded, nextDay);
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        await using (var tasksDb = f.OpenTasks())
        {
            tasksDb.Set<Routine>().Add(Routine.Create(RoutineId.New(), family, RoutineName.Create("ROUTINE-OUTSIDE-SELECTED-GRANT"),
                RoutineScope.Members, RoutineKind.Scheduled, color, RoutineSchedule.Daily(), [MemberId.From(f.ManagerPersonId)], f.Clock.Now.UtcDateTime));
            await tasksDb.SaveChangesAsync();
        }

        await db.SaveCalendarAsync();
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Agenda"], false, [allowed.Id.Value, nextDay.Id.Value], "Europe/Madrid", 1, false,
                settings.Disclosures.Revision, true)));

        f.Sql.Readers.Clear();
        var sentAt = f.Clock.Now.UtcDateTime;
        await harness.Process([
            TelegramIngressPrivacyTests.Update("Hey, Herd! ¿Qué toca hoy?", updateId: 100, sent: sentAt),
            TelegramIngressPrivacyTests.Update("@fixture_bot ¿Qué toca hoy?", updateId: 101, sent: sentAt),
            TelegramIngressPrivacyTests.Update("@other_bot ¿Qué toca hoy?",
                new[] { new { type = "mention", offset = 0, length = 10 } }, updateId: 102, sent: sentAt),
        ]);
        Assert.DoesNotContain(f.Sql.Readers, sql => sql.Contains("calendar_events", StringComparison.OrdinalIgnoreCase));
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync());
        Assert.Empty(f.Messages.Sent);

        var execution = await harness.Mention("Hey, @fixture_bot! ¿Qué toca hoy?", 103);
        Assert.True(await harness.Produce(execution));
        await harness.Deliver(execution);
        var reply = Assert.Single(f.Messages.Sent);
        Assert.Equal(TelegramDatabaseFixture.ChatId, reply.ChatId);
        Assert.Equal(20, reply.Reply);
        Assert.Contains("DomusMind · consulta directa", reply.Text);
        Assert.Contains("Agenda · martes 22 de diciembre de 2026 · Europe/Madrid", reply.Text);
        Assert.Contains("Ensayo compartido", reply.Text);
        Assert.DoesNotContain("OUTSIDE-AGENDA-GRANT", reply.Text);
        Assert.DoesNotContain("ROUTINE-OUTSIDE-SELECTED-GRANT", reply.Text);
        Assert.DoesNotContain("OTHER-CIVIL-DAY", reply.Text);
        Assert.DoesNotContain("OWNER-ONLY-", reply.Text);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task SharedAgendaIncludesNewEntriesAndStillAnswersWhenPublicationIsPaused()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        f.Clock.Now = DateTimeOffset.Parse("2026-12-21T23:10:00Z");
        var day = new DateOnly(2026, 12, 22);
        var family = FamilyId.From(f.FamilyId);
        CalendarEvent Plan(string title, EventTime time) => CalendarEvent.Create(CalendarEventId.New(), family,
            EventTitle.Create(title), null, time, HexColor.From("#AABBCC"), f.Clock.Now.UtcDateTime);
        await using var db = f.Open();
        db.CalendarEvents.AddRange(Plan("Control de todo el día", EventTime.Day(day)),
            Plan("Plan de la tarde", EventTime.Moment(day, new TimeOnly(16, 30))),
            Plan("CONTROL-DIA-SIGUIENTE", EventTime.Day(day.AddDays(1))));
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();

        await db.SaveCalendarAsync();
        var harness = await TelegramAnswerHarness.CreateAsync(f, capabilities: ["Agenda"]);
        await using (var settingsDb = f.Open())
        {
            var household = await settingsDb.Families.SingleAsync(x => x.Id == family);
            household.UpdateSettings(household.Name, "es", null, null, f.Clock.Now.UtcDateTime, "Europe/Madrid");
            await settingsDb.SaveFamiliesAsync();
            await settingsDb.SaveChangesAsync();
        }
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        var setup = await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId));
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        var job = await f.Send(new SaveTelegramSharedAgendaCommand(f.FamilyId, f.ManagerId,
            new(setup.Pairing!.Id, setup.Pairing.Generation, null, null, settings.Disclosures.Revision,
                true, true, "09:00")));
        var configured = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.True(configured.ConsentCurrent);
        Assert.True(configured.Publishing);

        db.CalendarEvents.Add(Plan("Plan nuevo de la mañana", EventTime.Moment(day, new TimeOnly(9, 0))));
        var shopping = SharedList.Create(ListId.New(), family, ListName.Create("Mercado"), ListKind.Create("shopping"), null, null, null, f.Clock.Now.UtcDateTime);
        shopping.AddItem(ListItemId.New(), ListItemName.Create("Leche para el desayuno"), "2 l", null, f.Clock.Now.UtcDateTime);
        db.Lists.Add(shopping);
        var car = Asset.Create(AssetId.New(), family, "Coche familiar", "Vehicle");
        car.UpdateDetails(car.Name, car.Category, null, null, "SYNTHETIC-SERIAL-NOT-DISCLOSED");
        var archived = Asset.Create(AssetId.New(), family, "ARCHIVED-SYNTHETIC-ASSET", "Property");
        archived.Archive();
        await using var assetDb = f.OpenAssets();
        assetDb.Set<Asset>().AddRange(car, archived);
        await assetDb.SaveChangesAsync();
        db.CalendarContext.Set<TimelineNote>().Add(TimelineNote.Create(TimelineNoteId.New(), family, day, "Traer el paraguas"));
        var routine = Routine.Create(RoutineId.New(), family, RoutineName.Create("Recoger el reciclaje"),
            RoutineScope.Household, RoutineKind.Scheduled, HexColor.From("#AABBCC"),
            RoutineSchedule.Daily(new TimeOnly(18, 30)), targetMembers: [], f.Clock.Now.UtcDateTime);
        var memberRoutine = Routine.Create(RoutineId.New(), family, RoutineName.Create("Uniforme del gestor"),
            RoutineScope.Members, RoutineKind.Scheduled, HexColor.From("#AABBCC"),
            RoutineSchedule.Daily(new TimeOnly(19, 30)), targetMembers: [MemberId.From(f.ManagerPersonId)], f.Clock.Now.UtcDateTime);
        await using (var tasksDb = f.OpenTasks())
        {
            tasksDb.Set<Routine>().AddRange(routine, memberRoutine);
            await tasksDb.SaveChangesAsync();
        }
        var meals = MealPlan.Create(MealPlanId.New(), family, day.AddDays(-1), true, f.Clock.Now.UtcDateTime);
        meals.UpdateSlot(DomusMind.Domain.MealPlanning.Enums.DayOfWeek.Tuesday, MealType.Lunch, MealSourceType.FreeText,
            null, "Sopa compartida", null, false, false, f.Clock.Now.UtcDateTime);
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        await db.SaveCalendarAsync();
        await using var mealDb = f.OpenMeals();
        mealDb.Set<MealPlan>().Add(meals);
        await mealDb.SaveChangesAsync();
        await db.SaveListsAsync();
        await f.Send(new PauseTelegramPublicationCommand(f.FamilyId, f.ManagerId, job.Id, configured.JobRevision!.Value));
        var paused = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.True(paused.ConsentCurrent);
        Assert.False(paused.Publishing);

        var execution = await harness.Mention("Hey, @fixture_bot! ¿Qué hay hoy?");
        Assert.True(await harness.Produce(execution));
        await harness.Deliver(execution);
        var text = Assert.Single(f.Messages.Sent).Text;
        Assert.Contains("Agenda · martes 22 de diciembre de 2026 · Europe/Madrid", text);
        Assert.Contains("Todo el día\n• Control de todo el día (Plan)", text);
        Assert.Contains("Por hora\n• 09:00 · Plan nuevo de la mañana (Plan)\n• 16:30 · Plan de la tarde (Plan)", text);
        Assert.Contains("/agenda?date=2026-12-22", text);
        Assert.Contains("18:30 · Recoger el reciclaje (Rutina)", text);
        Assert.Contains("Almuerzo · Sopa compartida (Plan de comidas)", text);
        Assert.Contains("Traer el paraguas (Nota de Agenda)", text);
        Assert.Contains("19:30 · Uniforme del gestor (Rutina) · Manager", text);
        Assert.DoesNotContain("CONTROL-DIA-SIGUIENTE", text);
        Assert.DoesNotContain("OWNER-ONLY-EXTERNAL-SENTINEL", text);
        var purchase = await harness.Mention("@fixture_bot ¿Qué falta por comprar?", 101);
        Assert.True(await harness.Produce(purchase));
        await harness.Deliver(purchase);
        Assert.Contains("Mercado\n• Leche para el desayuno · 2 l", f.Messages.Sent[1].Text);

        var assets = await harness.Mention("@fixture_bot ¿Qué hay en Mis cosas?", 102);
        Assert.True(await harness.Produce(assets));
        await harness.Deliver(assets);
        Assert.Contains("Coche familiar · Vehículo", f.Messages.Sent[2].Text);
        Assert.DoesNotContain("SYNTHETIC-SERIAL-NOT-DISCLOSED", f.Messages.Sent[2].Text);
        Assert.DoesNotContain("ARCHIVED-SYNTHETIC-ASSET", f.Messages.Sent[2].Text);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task ShoppingQuestionNamesSharedListsAndOmitsPurchasedItems()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var harness = await TelegramAnswerHarness.CreateAsync(f);
        var family = FamilyId.From(f.FamilyId);
        var now = f.Clock.Now.UtcDateTime;
        SharedList ShoppingList(string title, string kind) => SharedList.Create(ListId.New(), family,
            ListName.Create(title), ListKind.Create(kind), null, null, null, now);
        var supermarket = ShoppingList("Supermercado", "shopping");
        supermarket.AddItem(ListItemId.New(), ListItemName.Create("Leche"), "2 l", null, now);
        var bought = supermarket.AddItem(ListItemId.New(),
            ListItemName.Create("PRODUCTO-COMPRADO"), null, null, now);
        supermarket.ToggleItem(bought.Id, null, now);
        var bakery = ShoppingList("Panadería", "Shopping");
        bakery.AddItem(ListItemId.New(), ListItemName.Create("Baguette"), null, null, now);
        var privateList = ShoppingList("COMPRA-PRIVADA", "shopping");
        privateList.AddItem(ListItemId.New(), ListItemName.Create("PRODUCTO-PRIVADO"), null, null, now);
        await using (var seed = f.Open())
        {
            seed.Lists.AddRange(supermarket, bakery, privateList);
            seed.ListsContext.Entry(privateList).Property(x => x.Visibility).CurrentValue = ListVisibility.Private;
            await seed.SaveFamiliesAsync();
            await seed.SaveChangesAsync();
            await seed.SaveCalendarAsync();
            await seed.SaveListsAsync();
        }
        var execution = await harness.Mention("@fixture_bot ¿Qué falta por comprar?");
        Assert.True(await harness.Produce(execution));
        await harness.Deliver(execution);
        var reply = Assert.Single(f.Messages.Sent).Text;
        Assert.Contains("Pendiente de comprar", reply);
        Assert.Contains("Supermercado\n• Leche · 2 l", reply);
        Assert.Contains("Panadería\n• Baguette", reply);
        Assert.DoesNotContain("PRODUCTO-COMPRADO", reply);
        Assert.DoesNotContain("COMPRA-PRIVADA", reply);
        Assert.DoesNotContain("PRODUCTO-PRIVADO", reply);
        Assert.DoesNotContain("Pan compartido", reply);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task EmptyAgendaAndUnavailableAgendaHaveDifferentReplies()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var harness = await TelegramAnswerHarness.CreateAsync(f, capabilities: ["Agenda"]);
        var empty = await harness.Mention("@fixture_bot agenda del 2026-12-22");
        Assert.True(await harness.Produce(empty));
        await harness.Deliver(empty);
        Assert.Contains("No hay entradas compartidas para este día.", Assert.Single(f.Messages.Sent).Text);

        var unavailable = await harness.Mention("@fixture_bot agenda del 2026-12-22", 101);
        f.Sql.BeforeRead = sql =>
        {
            if (sql.Contains("calendar_events", StringComparison.OrdinalIgnoreCase))
                throw new TimeoutException("SYNTHETIC_PROJECTION_FAILURE");
        };
        Assert.True(await harness.Produce(unavailable));
        f.Sql.BeforeRead = null;
        await harness.Deliver(unavailable);
        var text = f.Messages.Sent[1].Text;
        Assert.Contains("La Agenda no está disponible en este momento.", text);
        Assert.DoesNotContain("No hay entradas compartidas", text);
        Assert.DoesNotContain("SYNTHETIC_PROJECTION_FAILURE", text);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task InferenceHasEmptyHistoryMinimalSharedContextEffectiveFallbackAndNoWriteTools()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f, true);
        f.Routes.Targets = [f.Routes.Targets[0], new(Guid.NewGuid(), "Synthetic fallback", "Local", "Ollama", "http://loopback.fixture.invalid", "fallback-model", null)];
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Agenda", "Tasks", "Lists", "Areas"], true, [], "Europe/Madrid", 1, true, settings.Disclosures.Revision, true)));
        f.Assistant.Fallback = true;
        var id = await h.Mention("@fixture_bot compara las listas de la familia");
        Assert.True(await h.Produce(id)); await h.Deliver(id);
        Assert.Equal(1, f.Assistant.Calls); var request = f.Assistant.Last!;
        Assert.Empty(request.Conversation); Assert.False(request.CanStageProposal); Assert.NotNull(request.ExpectedRouteFingerprint);
        Assert.Contains("Pan compartido", request.AuthorizedContext);
        Assert.DoesNotContain("PRIVATE-", request.AuthorizedContext); Assert.DoesNotContain("UNKNOWN-", request.AuthorizedContext);
        Assert.DoesNotContain("OWNER-ONLY-", request.AuthorizedContext); Assert.DoesNotContain("CROSS-HOUSEHOLD-", request.AuthorizedContext);
        Assert.DoesNotContain("private@fixture", request.AuthorizedContext); Assert.DoesNotContain("ResourceId", request.AuthorizedContext);
        var text = string.Join("\n", f.Messages.Sent.Select(x => x.Text));
        Assert.Contains("Synthetic fallback", text); Assert.Contains("fallback-model", text); Assert.Contains("proveedor alternativo", text);
    }

    [TelegramPostgreSqlFact]
    public async Task UnavailableActionsStayInTelegramWithoutCopyingStagingOrChangingRecords()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f, true);
        var id = await h.Mention("@fixture_bot añade SECRET-REQUEST-CONTENT a la lista");
        Assert.True(await h.Produce(id)); await h.Deliver(id);
        Assert.Equal(0, f.Assistant.Calls);
        var text = Assert.Single(f.Messages.Sent).Text;
        Assert.Contains("No se ha guardado ningún cambio", text);
        Assert.DoesNotContain("/inbox", text); Assert.DoesNotContain("SECRET-REQUEST-CONTENT", text);
        Assert.DoesNotContain("?", text); Assert.DoesNotContain("token", text, StringComparison.OrdinalIgnoreCase);
        await using var db = f.Open(); Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*)::integer AS \"Value\" FROM inbox.inbox_items").SingleAsync()); Assert.Empty(await db.EventLog.ToListAsync());
        Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*)::integer AS \"Value\" FROM tasks.household_tasks").SingleAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task ModelProposalCannotStageOrExecuteAndUnavailableProviderIsHonest()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f, true);
        f.Assistant.Proposal = new("CreatePlan", null, null, "UNAUTHORIZED-MODEL-WRITE", null, null, null, null, null, null, null, null);
        var first = await h.Mention("@fixture_bot compara la agenda de hoy");
        Assert.True(await h.Produce(first)); await h.Deliver(first);
        Assert.Contains("No se ha guardado ningún cambio", Assert.Single(f.Messages.Sent).Text);
        Assert.DoesNotContain("/inbox", f.Messages.Sent[0].Text); Assert.DoesNotContain("UNAUTHORIZED-MODEL-WRITE", f.Messages.Sent[0].Text);
        f.Assistant.Unavailable = true; var second = await h.Mention("@fixture_bot recomienda prioridades para las tareas", 101);
        Assert.True(await h.Produce(second)); await h.Deliver(second);
        var text = f.Messages.Sent[^1].Text; Assert.Contains("no está disponible", text);
        Assert.DoesNotContain("fixture error", text); Assert.DoesNotContain("provider.fixture", text);
        await using var db = f.Open(); Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*)::integer AS \"Value\" FROM inbox.inbox_items").SingleAsync()); Assert.Equal(2, await db.CalendarEvents.CountAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task CapabilityResourceAndVisibilityLimitsCannotExpandThroughTheQuestion()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f, false, ["Areas"]);
        var id = await h.Mention("@fixture_bot listas compartidas");
        Assert.True(await h.Produce(id)); await h.Deliver(id);
        Assert.Contains("no está autorizada", Assert.Single(f.Messages.Sent).Text);
        Assert.DoesNotContain("Pan compartido", f.Messages.Sent[0].Text); Assert.Equal(0, f.Assistant.Calls);
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Lists"], false, [h.PrivateListId], "Europe/Madrid", 1, false, settings.Disclosures.Revision, true))));
        await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Lists"], false, [h.SharedListId], "Europe/Madrid", 1, false, settings.Disclosures.Revision, true)));
        var second = await h.Mention("@fixture_bot listas compartidas", 101);
        Assert.True(await h.Produce(second)); await h.Deliver(second);
        Assert.Contains("Pan compartido", f.Messages.Sent[^1].Text); Assert.DoesNotContain("PRIVATE-", f.Messages.Sent[^1].Text);
    }

    [TelegramPostgreSqlFact]
    public async Task RemoteIdentityChecksRunBeforeFencedProofTransaction()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await f.Pair();
        await using var scope = f.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DomusMind.Infrastructure.Persistence.DomusMindDbContext>();
        var lease = (await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>().AcquireAsync(TelegramDatabaseFixture.BotId, f.Process.Id, default))!;
        var challenge = await f.Send(new BeginTelegramIdentityCommand(f.FamilyId, f.ManagerId));
        f.Bot.BeforeCall = () => Assert.Null(db.Database.CurrentTransaction);
        await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(new(TelegramDatabaseFixture.BotId, "fixture_bot"),
            lease.OwnerId, lease.Epoch, TelegramMentionFilter.Normalize([TelegramIngressPrivacyTests.Update(challenge.Instruction, sent: f.Clock.Now.UtcDateTime)],
                new(TelegramDatabaseFixture.BotId, "fixture_bot")), default);
        f.Bot.BeforeCall = null;
        Assert.NotNull((await db.Set<TelegramBindingChallengeRecord>().SingleAsync()).ObservedAtUtc);
        Assert.Equal(101, (await db.Set<TelegramStreamRecord>().SingleAsync()).NextOffset);
    }
}
