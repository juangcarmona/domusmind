using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramFamilyActionsPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Named_list_uses_separate_consent_and_executes_once_with_a_lost_commit_acknowledgement()
    {
        var planner = new FixturePlanner(_ => new TelegramFamilyIntent.CreateShoppingList("Compra para Navidad"));
        var fault = new LoseCommittedShoppingAcknowledgement();
        await using var scenario = await ShoppingScenario.CreateAsync(fault, configure: planner.Register, inference: true, readCapabilities: ["Agenda", "Lists"]);
        var h = scenario.Answers;
        var f = h.Fixture;
        planner.Fixture = f;
        const string utterance = "@fixture_bot crea una lista de la compra para Navidad";

        var offer = await Reply(h, utterance, 111);
        Assert.Contains("Compra para Navidad", offer);
        Assert.DoesNotContain("@fixture_bot", offer);
        Assert.DoesNotContain("DomusMind", offer);
        var prompt = f.Messages.Keyboards.Last();
        Assert.Equal(["Activar y crear", "Cancelar"], prompt.Buttons.Select(x => x.Text));
        Assert.Contains("miembros vinculados", offer);
        Assert.Equal(utterance, Assert.Single(planner.Inputs).Text);
        Assert.NotEqual(Guid.Empty, planner.Inputs[0].TurnId);
        await using (var before = f.Open()) Assert.Empty(await before.Lists.ToListAsync());
        await h.Process([Press(f, 112, "Activar y crear", sender: TelegramDatabaseFixture.HumanId + 1)]);
        await using (var db = f.Open())
            Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 112));

        fault.Arm();
        var confirmation = Press(f, 113, "Activar y crear");
        var repeated = Press(f, 114, "Activar y crear");
        var first = await Accept(h, confirmation, 113);
        Assert.True(await h.Produce(first));
        Assert.True(fault.FaultOccurred);
        await h.Deliver(first);
        Assert.Contains("He creado", f.Messages.Sent.Last().Text);
        await h.Process([confirmation, repeated]);
        await using var after = f.Open();
        var list = Assert.Single(await after.Lists.Include(x => x.Items).ToListAsync());
        Assert.Equal("Compra para Navidad", list.Name.Value);
        Assert.Equal("shopping", list.Kind.Value);
        Assert.Empty(list.Items);
        Assert.EndsWith($"/lists/{list.Id.Value:D}", f.Messages.Keyboards.Last().Buttons.Last().Url);
        Assert.Equal(["callback-112", "callback-113", "callback-114"], f.Messages.AcknowledgedCallbacks);
        Assert.Equal(1, await after.Set<TelegramExecutionRecord>().CountAsync(row => row.UpdateId == 113));
        Assert.False(await after.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 114));
        var integration = await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId));
        Assert.True(integration.FamilyActions!.Enabled);

        var catalog = await Reply(h, "/lists@fixture_bot", 115);
        Assert.Contains("Compra para Navidad", catalog);
        Assert.DoesNotContain("Sin productos pendientes", catalog);

    }

    [TelegramPostgreSqlFact]
    public async Task Agenda_clarifies_the_hour_and_tells_only_an_overlap_with_a_known_end()
    {
        var firstTurn = true;
        var planner = new FixturePlanner(input =>
        {
            if (!firstTurn) return new TelegramFamilyIntent.CreateSelfAgendaEvent("Ensayo", input.HouseholdDate!.Value, new(20, 0));
            firstTurn = false;
            return new ClarifyTime(new(8, 0), new(20, 0));
        });
        await using var scenario = await ShoppingScenario.CreateAsync(configure: planner.Register, inference: true, readCapabilities: ["Agenda", "Lists"]);
        var h = scenario.Answers;
        var f = h.Fixture;
        planner.Fixture = f;
        await SetConsent(f, true);
        await using (var db = f.Open())
        {
            var home = await db.Families.SingleAsync();
            home.UpdateSettings(home.Name, home.PrimaryLanguageCode, home.FirstDayOfWeek,
                home.DateFormatPreference, f.Clock.Now.UtcDateTime, "Europe/Madrid");
            db.CalendarEvents.Add(Event("Lleva el jersey", EventTime.Day(h.Day), f));
            db.CalendarEvents.Add(Event("Recordatorio puntual", EventTime.Moment(h.Day, new(19, 30)), f));
            await db.SaveFamiliesAsync();
            await db.SaveChangesAsync();
            await db.SaveCalendarAsync();
        }
        var clarification = await Reply(h, "@fixture_bot añade que hoy tengo ensayo a las8", 120);
        Assert.Contains("08:00", clarification);
        Assert.Contains("20:00", clarification);
        const string explicitTime = "@fixture_bot añade ensayo hoy a las20:00 para mí";
        var offer = await Reply(h, explicitTime, 121);
        Assert.Contains("¿Añado «Ensayo»", offer);
        Assert.DoesNotContain("Coincide", offer);
        await using (var db = f.Open())
        {
            db.CalendarEvents.Add(Event("Cita con intervalo real", EventTime.Range(h.Day, new(19, 45), h.Day, new(20, 15)), f));
            await db.SaveFamiliesAsync();
            await db.SaveChangesAsync();
            await db.SaveCalendarAsync();
        }
        const string overlap = "Coincide con «Cita con intervalo real», de 19:45 a 20:15.";
        var created = await ButtonReply(h, 122, "Añadir Ensayo");
        Assert.Contains("Añadí «Ensayo»", created);
        Assert.Contains(overlap, created);
        Assert.Contains(overlap, await Reply(h, explicitTime, 123));
        Assert.Equal(h.Day, planner.Inputs[^1].HouseholdDate);
        await using var after = f.Open();
        Assert.Equal(4, await after.CalendarEvents.CountAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task First_use_with_an_overlap_applies_both_the_policy_and_the_plan()
    {
        var planner = new FixturePlanner(input => new TelegramFamilyIntent.CreateSelfAgendaEvent(
            "Ensayo", input.HouseholdDate!.Value, new(20, 0)));
        await using var scenario = await ShoppingScenario.CreateAsync(configure: planner.Register, inference: true, readCapabilities: ["Agenda", "Lists"]);
        var h = scenario.Answers;
        var f = h.Fixture;
        planner.Fixture = f;
        await EnableAgendaActionsAsync(f, approve: false);
        var offer = await Reply(h, "@fixture_bot añade ensayo hoy a las20:00 para mí", 125);
        await using var db = f.Open();
        db.CalendarEvents.Add(Event("Otro compromiso", EventTime.Range(h.Day, new(19, 30), h.Day, new(20, 30)), f));
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        await db.SaveCalendarAsync();
        var response = await ButtonReply(h, 126, "Activar y añadir");
        Assert.Contains("Coincide con «Otro compromiso», de 19:30 a 20:30.", response);
        Assert.DoesNotContain("/inbox", response);
        Assert.Equal(2, await db.CalendarEvents.CountAsync());
        Assert.True((await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).FamilyActions!.Enabled);
    }

    [TelegramPostgreSqlFact]
    public async Task Manager_disable_after_the_offer_blocks_confirmation_and_delivery()
    {
        var planner = new FixturePlanner(_ => new TelegramFamilyIntent.CreateShoppingList("Compra familiar"));
        await using var scenario = await ShoppingScenario.CreateAsync(configure: planner.Register, inference: true, readCapabilities: ["Agenda", "Lists"]);
        var h = scenario.Answers;
        var f = h.Fixture;
        planner.Fixture = f;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => SetConsent(f, true, f.MemberId));
        await SetConsent(f, true);
        var offer = await Reply(h, "@fixture_bot crea una lista de compra", 130);
        Assert.Contains("Compra familiar", offer);
        var id = await Accept(h, Press(f, 131, "Crear lista"), 131);
        await SetConsent(f, false);
        Assert.False(await h.Produce(id));
        await h.Deliver(id);
        Assert.Single(f.Messages.Sent);
        await using var db = f.Open();
        Assert.Empty(await db.Lists.ToListAsync());
    }

    private static CalendarEvent Event(string title, EventTime time, TelegramDatabaseFixture f)
    {
        var item = CalendarEvent.Create(CalendarEventId.New(), FamilyId.From(f.FamilyId),
            EventTitle.Create(title), null, time, HexColor.From("#AABBCC"), f.Clock.Now.UtcDateTime);
        item.AddParticipant(MemberId.From(f.ManagerPersonId));
        return item;
    }

    internal static async Task SetConsent(TelegramDatabaseFixture f, bool enabled, Guid? actor = null)
    {
        var status = await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId));
        var pairing = status.Pairing!;
        await f.Send(new SetTelegramShoppingConsentCommand(f.FamilyId, actor ?? f.ManagerId,
            new(pairing.Id, pairing.Generation, status.FamilyActions!.Revision, enabled, FamilyActions: true,
                DisclosureRevision: status.FamilyActions.DisclosureRevision)));
    }

    internal static async Task<string> Reply(TelegramAnswerHarness h, string message, long update)
    {
        var id = await h.Mention(message, update);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        return h.Fixture.Messages.Sent.Last().Text;
    }

    internal static JsonElement Press(TelegramDatabaseFixture f, long update, string label,
        long sender = TelegramDatabaseFixture.HumanId, long? messageId = null, int date = 1, bool isBot = false)
    {
        var message = f.Messages.Keyboards.Last(x => x.Buttons.Any(b => b.Text == label && b.CallbackData is not null));
        return JsonSerializer.SerializeToElement(new
        {
            update_id = update,
            callback_query = new
            {
                id = $"callback-{update}", from = new { id = sender, is_bot = isBot },
                data = message.Buttons.Single(x => x.Text == label).CallbackData,
                message = new
                {
                    message_id = messageId ?? message.MessageId, date,
                    chat = new { id = TelegramDatabaseFixture.ChatId, type = "supergroup" },
                    from = new { id = TelegramDatabaseFixture.BotId, is_bot = true },
                },
            },
        });
    }

    internal static async Task<Guid> Accept(TelegramAnswerHarness h, JsonElement message, long update)
    {
        await h.Process([message]);
        await using var db = h.Fixture.Open();
        return await db.Set<TelegramExecutionRecord>().Where(row => row.UpdateId == update)
            .Select(row => row.Id).SingleAsync();
    }

    internal static async Task<string> ButtonReply(TelegramAnswerHarness h, long update, string label)
    {
        var id = await Accept(h, Press(h.Fixture, update, label), update);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        return h.Fixture.Messages.Sent.Last().Text;
    }

    private sealed record PlannerInput(Guid TurnId, string Text, DateOnly? HouseholdDate);

    /// <summary>The scripted planner asks which of two hours the person means.</summary>
    private sealed record ClarifyTime(TimeOnly First, TimeOnly Second) : TelegramFamilyIntent("clarify");

    private sealed class FixturePlanner(Func<PlannerInput, TelegramFamilyIntent> plan) : ITelegramPlanningWork
    {
        public List<PlannerInput> Inputs { get; } = [];
        public TelegramDatabaseFixture Fixture { get; set; } = null!;

        public void Register(IServiceCollection services)
        {
            services.AddSingleton<ITelegramPlanningWork>(this);
            services.AddScoped<TelegramFamilyActionPlanning>();
        }

        public async Task<string?> InterpretAsync(TelegramPlanningInput input, CancellationToken ct) =>
            (await InterpretWithFactsAsync(input, ct))?.Plan;

        public Task<TelegramPlanningReply?> InterpretWithFactsAsync(TelegramPlanningInput input, CancellationToken ct)
        {
            var scripted = new PlannerInput(input.Scope.ExecutionId, input.Text, DateOnly.FromDateTime(input.LocalTime.DateTime));
            Inputs.Add(scripted);
            return plan(scripted) switch
            {
                TelegramFamilyIntent.CreateShoppingList list => TelegramFixtureConversation.RunToolAsync(Fixture, input,
                    TelegramToolNames.OfferShopping, new { operation = "create", list = list.Name }, null, null, ct,
                    fromGroupMessages: true),
                TelegramFamilyIntent.CreateSelfAgendaEvent agenda => TelegramFixtureConversation.RunToolAsync(Fixture, input,
                    TelegramToolNames.OfferPlan, new { title = agenda.Title, date = agenda.Date, time = agenda.Time }, null, null, ct),
                ClarifyTime => Task.FromResult<TelegramPlanningReply?>(new("¿08:00 o 20:00?", [])),
                _ => throw new InvalidOperationException("The scripted response has no corresponding tool."),
            };
        }
    }
}
