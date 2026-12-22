using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Infrastructure.Tests.Integrations.Herd;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramFamilyActionsPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Https_planner_proposes_and_owning_commands_create_a_point_plan_and_named_list_once()
    {
        var requests = new List<JsonNode>();
        await using var server = await StartPlannerAsync(requests);
        var lostCommit = new LoseCommittedShoppingAcknowledgement();
        await using var scenario = await ShoppingScenario.CreateAsync(lostCommit, configure: services => RegisterPlanner(services, server));
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f, approve: false);

        var explicitOffer = await Reply(h, "@fixture_bot añade ensayo hoy a las20:00 para mí", 170);
        Assert.Contains("20:00", explicitOffer);
        Assert.Equal(f.FamilyId, Assert.Single(requests)["householdId"]!.GetValue<Guid>());
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        Assert.Equal(pairing.Id, requests[0]["audience"]!["id"]!.GetValue<Guid>());
        Assert.DoesNotContain("memberId", requests[0].ToJsonString());

        await using var db = f.Open();
        Assert.Empty(await db.CalendarEvents.ToListAsync());
        var confirmation = ApproveFirstUse(explicitOffer);
        lostCommit.Arm();
        f.Messages.Result = new("Uncertain", "transport_unknown");
        var confirmed = await Reply(h, confirmation, 171);
        Assert.True(lostCommit.FaultOccurred);
        Assert.Contains("Añadí «Ensayo»", confirmed);
        Assert.Contains($"/agenda?date={h.Day:yyyy-MM-dd}", confirmed);
        var sent = f.Messages.Sent.Count;
        var receipt = await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleAsync(row => row.UpdateId == 171);
        Assert.Equal("Uncertain", receipt.State);
        await h.Deliver(receipt.Id);
        Assert.Equal(sent, f.Messages.Sent.Count);
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7002);
        await h.Process([scenario.Update(confirmation, 171), scenario.Update(confirmation, 172)]);
        var plan = Assert.Single(await db.CalendarEvents.AsNoTracking().ToListAsync());
        Assert.Equal(EventTimeKind.Moment, plan.Time.Kind);
        Assert.Null(plan.Time.EndTime);
        Assert.Null(plan.Time.EndDate);
        Assert.Equal(new TimeOnly(20, 0), plan.Time.Time);
        Assert.Equal(f.ManagerPersonId, Assert.Single(plan.ParticipantIds).Value);

        var shoppingOffer = await Reply(h, "@fixture_bot crea una lista de la compra para Navidad", 173);
        Assert.Contains("Navidad", shoppingOffer);
        Assert.Contains("/lists/", await Reply(h, Confirm(shoppingOffer), 174));
        var typoOffer = await Reply(h, "@fixture_bot CVrea una lsita de la comrpa para navbidad", 175);
        Assert.Contains("Navidad", typoOffer);
        Assert.Contains("/lists/", await Reply(h, Confirm(typoOffer), 176));
        Assert.Equal(2, await db.Lists.CountAsync());
        Assert.Equal(3, requests.Count);
    }

    [TelegramPostgreSqlFact]
    public Task Clock_reply_from_bare_hour_survives_no_choices() => QualifyFallbackAsync(guessedTime: false);

    [TelegramPostgreSqlFact]
    public Task Clock_reply_from_bare_hour_survives_a_guessed_time() => QualifyFallbackAsync(guessedTime: true);

    private static async Task QualifyFallbackAsync(bool guessedTime)
    {
        var requests = new List<JsonNode>();
        await using var server = await StartPlannerAsync(requests, guessedTime);
        await using var scenario = await ShoppingScenario.CreateAsync(configure: services => RegisterPlanner(services, server));
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f, approve: false);
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7010);
        var prompt = await Reply(h, "@fixture_bot añade que hoy tengo ensayo a las8", 180);
        Assert.Contains("08:00", prompt);
        Assert.Contains("20:00", prompt);
        Assert.Contains("Responde a este mensaje", prompt);
        var plain = TelegramIngressPrivacyTests.Update("20:00", updateId: 181, sent: f.Clock.Now.UtcDateTime);
        await h.Process([plain, ClockReply(f, 182, 7010, TelegramDatabaseFixture.HumanId + 1), ClockReply(f, 183, 7009)]);
        await using var db = f.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId >= 181));
        Assert.Single(requests);

        var continuation = ClockReply(f, 184, 7010);
        await h.Process([continuation]);
        var id = (await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleAsync(row => row.UpdateId == 184)).Id;
        Assert.True(await h.Produce(id));
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7011);
        await h.Deliver(id);
        var offer = f.Messages.Sent.Last().Text;
        Assert.Contains("¿Añado «Ensayo»", offer);
        Assert.Equal("añade que hoy tengo ensayo a las 20:00", requests[1]["text"]!.GetValue<string>());
        Assert.Equal("agenda.create", Assert.Single(requests[1]["allowedIntents"]!.AsArray())!.GetValue<string>());
        Assert.Empty(await db.CalendarEvents.ToListAsync());
        await h.Process([continuation, ClockReply(f, 185, 7010)]);
        var repeated = (await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleAsync(row => row.UpdateId == 185)).Id;
        Assert.True(await h.Produce(repeated));
        await h.Deliver(repeated);
        Assert.Contains("aclaración ya no está disponible", f.Messages.Sent.Last().Text);
        Assert.Equal(2, requests.Count);
        Assert.Contains("Añadí «Ensayo»", await Reply(h, ApproveFirstUse(offer), 186));
        Assert.Single(await db.CalendarEvents.ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task Revocation_prevents_an_admitted_clock_reply_and_an_admitted_plan_confirmation()
    {
        var requests = new List<JsonNode>();
        await using var server = await StartPlannerAsync(requests);
        await using var scenario = await ShoppingScenario.CreateAsync(configure: services => RegisterPlanner(services, server));
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        var offer = await Reply(h, "@fixture_bot añade ensayo hoy a las20:00 para mí", 190);
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7020);
        await Reply(h, "@fixture_bot añade que hoy tengo ensayo a las 8", 191);
        await h.Process([ClockReply(f, 192, 7020)]);
        var confirm = await h.Mention(Confirm(offer), 193);
        await SetConsent(f, false);
        await using var db = f.Open();
        var continuation = await db.Set<TelegramExecutionRecord>().SingleAsync(row => row.UpdateId == 192);
        Assert.False(await h.Produce(continuation.Id));
        Assert.False(await h.Produce(confirm));
        await h.Deliver(confirm);
        Assert.Equal(2, requests.Count);
        Assert.Equal(2, f.Messages.Sent.Count);
        Assert.Empty(await db.CalendarEvents.ToListAsync());

        await SetConsent(f, true);
        var next = await Reply(h, "@fixture_bot añade ensayo hoy a las20:00 para mí", 194);
        var written = await h.Mention(Confirm(next), 195);
        Assert.True(await h.Produce(written));
        await SetConsent(f, false);
        await h.Deliver(written);
        Assert.Equal(3, f.Messages.Sent.Count);
        Assert.Single(await db.CalendarEvents.ToListAsync());
    }

    private static Task<HerdFamilyIntentLoopback> StartPlannerAsync(List<JsonNode> requests, bool? guessedTime = null)
    {
        var golden = HerdFamilyIntentLoopback.Golden();
        return HerdFamilyIntentLoopback.StartAsync(request =>
        {
            requests.Add(request);
            var text = request["text"]!.GetValue<string>();
            var source = text.Contains("20:00", StringComparison.Ordinal) ? "agendaProposed"
                : text.StartsWith("CVrea", StringComparison.Ordinal) || text.StartsWith("crea ", StringComparison.Ordinal)
                    ? "shoppingProposed" : "clarify";
            if (source == "clarify" && guessedTime == true) source = "agendaProposed";
            var reply = golden[source]!.DeepClone();
            if (source == "clarify" && guessedTime == false) reply["clarification"]!["choices"] = null;
            reply["turnId"] = request["turnId"]!.DeepClone();
            if (source == "agendaProposed")
            {
                reply["proposal"]!["arguments"]!["date"] = request["householdDate"]!.DeepClone();
                reply["proposal"]!["arguments"]!["title"] = "Ensayo";
            }
            return Task.FromResult(reply);
        });
    }

    private static void RegisterPlanner(IServiceCollection services, HerdFamilyIntentLoopback server)
    {
        server.Register(services);
        services.AddScoped<TelegramFamilyActionPlanning>();
    }

    internal static async Task EnableAgendaActionsAsync(TelegramDatabaseFixture f, bool approve = true)
    {
        await using var db = f.Open();
        var home = await db.Families.SingleAsync(item => item.Id == FamilyId.From(f.FamilyId));
        home.UpdateSettings(home.Name, home.PrimaryLanguageCode, home.FirstDayOfWeek,
            home.DateFormatPreference, f.Clock.Now.UtcDateTime, "Europe/Madrid");
        await db.SaveChangesAsync();
        if (approve) await SetConsent(f, true);
    }

    internal static string Confirm(string offer) => "@fixture_bot " +
        Assert.Single(Regex.Matches(offer, @"confirma acción [A-F0-9]{16}")).Value;

    internal static string ApproveFirstUse(string offer)
    {
        var command = offer.TrimEnd().Split('\n')[^1];
        Assert.Matches(@"\A@fixture_bot activa acciones [A-F0-9]{16}\z", command);
        return command;
    }

    internal static JsonElement ClockReply(TelegramDatabaseFixture f, long update, long target,
        long sender = TelegramDatabaseFixture.HumanId) => JsonSerializer.SerializeToElement(new
    {
        update_id = update,
        message = new
        {
            message_id = update + 1000,
            date = f.Clock.Now.ToUnixTimeSeconds(),
            chat = new { id = TelegramDatabaseFixture.ChatId, type = "supergroup" },
            from = new { id = sender, is_bot = false },
            text = "20:00",
            reply_to_message = new { message_id = target, from = new { id = TelegramDatabaseFixture.BotId, is_bot = true },
                text = "This quoted text is neither trusted nor forwarded to the planner." },
        },
    });
}
