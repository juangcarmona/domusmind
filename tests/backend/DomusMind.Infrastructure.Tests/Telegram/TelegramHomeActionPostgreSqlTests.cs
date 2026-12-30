using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramHomeReadPostgreSqlTests;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>
/// Slice 5, Telegram: an action is shown first, confirmed once by the member who asked, in the conversation where it was
/// offered; security devices are refused with the place to use; a repeated confirmation sends nothing. Real PostgreSQL, the real
/// answer execution and a simulated Home Assistant.
/// </summary>
public sealed class TelegramHomeActionPostgreSqlTests
{
    private static Task<(TelegramDatabaseFixture Fixture, TelegramAnswerHarness Harness)> StartOfferAsync(bool security = false) =>
        StartAsync(planner: new RecordedHomePlanner
        {
            Tool = ToolNames.OfferHomeAction,
            Arguments = security ? new HomeActionToolRequest("Garage", "door", "open", null)
                : new HomeActionToolRequest("Living room", "light", "turn_off", null),
        });

    private static async Task<string> TapAsync(TelegramAnswerHarness h, long update, long message, string data)
    {
        var f = h.Fixture;
        await h.Process([JsonSerializer.SerializeToElement(new
        {
            update_id = update,
            callback_query = new
            {
                id = $"tap-{update}", from = new { id = TelegramDatabaseFixture.HumanId, is_bot = false }, data,
                message = new { message_id = message, date = 1,
                    chat = new { id = TelegramDatabaseFixture.ChatId, type = "supergroup" },
                    from = new { id = TelegramDatabaseFixture.BotId, is_bot = true },
                },
            },
        })]);
        await using var db = f.Open();
        var id = await db.Set<TelegramExecutionRecord>().Where(row => row.UpdateId == update)
            .Select(row => (Guid?)row.Id).SingleOrDefaultAsync();
        if (id is null) return "";
        Assert.True(await h.Produce(id.Value));
        await h.Deliver(id.Value);
        return f.Messages.Sent.Last().Text;
    }

    [TelegramPostgreSqlFact]
    public async Task One_button_confirms_two_climate_settings_with_native_limits_and_no_inference()
    {
        var parameters = JsonSerializer.SerializeToElement(new { hvac_mode = "heat", temperature = 30 });
        var planner = new RecordedHomePlanner
        {
            Tool = ToolNames.OfferHomeAction,
            Arguments = new TelegramHomeActionToolRequest(null, null, null, "Almorox", Actions:
                [new("climate.living", "climate.set_temperature", parameters, true),
                 new("climate.bedroom", "climate.set_temperature", parameters, true)]),
        };
        var integration = new SyntheticClimate();
        var (f, h) = await StartAsync(planner: planner, configure: services =>
            services.AddSingleton<IHomeActionAdapter>(integration), homeName: "Almorox");
        await using var disposable = f;
        await using (var db = f.OpenOperation())
        {
            var home = await db.HomeAssistantConnections.Include(x => x.Entities).SingleAsync();
            home.ObserveEntity("climate.living");
            home.ClassifyEntity("climate.living", "Living room", "climate", false);
            home.ObserveEntity("climate.bedroom");
            home.ClassifyEntity("climate.bedroom", "Bedroom", "climate", false);
            home.OpenToFamily(f.FamilyId, f.ManagerPersonId, f.Clock.GetUtcNow(), HomeDisclosure.Revision);
            await db.SaveChangesAsync();
        }

        var offer = await AskAsync(f, h, "@fixture_bot Synthetic request", 364);
        Assert.Contains("Almorox", offer);
        Assert.Contains("Living room", offer);
        Assert.Contains("Bedroom", offer);
        Assert.Contains("hvac_mode=heat", offer);
        Assert.Contains("temperature=30", offer);
        Assert.Contains("temperature=28", offer);
        Assert.Empty(integration.Sent);
        var buttons = f.Messages.Keyboards.Last();
        var confirm = Assert.Single(buttons.Buttons, button => button.CallbackData!.EndsWith('y'));

        var result = await TapAsync(h, 365, buttons.MessageId, confirm.CallbackData!);
        Assert.Contains("Living room", result);
        Assert.Contains("temperature=30", result);
        Assert.Contains("Bedroom", result);
        Assert.Contains("temperature=28", result);
        Assert.Equal(new[] { ("climate.living", 30m), ("climate.bedroom", 28m) },
            integration.Sent.Select(action => (action.EntityId, action.Arguments["temperature"].GetDecimal())));
        await TapAsync(h, 366, buttons.MessageId, confirm.CallbackData!);
        Assert.Equal(2, integration.Sent.Count);
        Assert.Equal(0, f.Assistant.Calls);

        await using var receipts = f.OpenOperation();
        var receipt = await receipts.HomeActionRecords.SingleAsync();
        Assert.Equal("Done", receipt.State);
        Assert.NotNull(receipt.BatchOutcome);
    }

    private sealed class SyntheticClimate : IHomeActionAdapter
    {
        internal List<HomePreparedAction> Sent { get; } = [];

        public Task<HomeSendResult> SendAsync(Guid connectionId, string entityId, HomeActionVerb verb, CancellationToken ct) =>
            throw new InvalidOperationException("The legacy transport must not be used.");

        public Task<IReadOnlyList<HomeDeviceAction>> DiscoverAsync(Guid connectionId, string entityId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HomeDeviceAction>>([new("climate.set_temperature",
                new Dictionary<string, HomeActionInput>
                {
                    ["hvac_mode"] = new("choice", Choices: ["heat", "off"]),
                    ["temperature"] = new("number", Minimum: 7, Maximum: entityId == "climate.living" ? 30 : 28),
                }, "°C")]);

        public Task<HomeSendResult> SendDiscoveredAsync(Guid connectionId, HomePreparedAction action, CancellationToken ct)
        {
            Sent.Add(action);
            return Task.FromResult(HomeSendResult.Accepted);
        }

        public Task<HomeReportedState?> ReadDiscoveredResultAsync(Guid connectionId, HomePreparedAction action, DateTimeOffset sentAt, CancellationToken ct) =>
            Task.FromResult<HomeReportedState?>(new($"heat, temperature={action.Arguments["temperature"].GetDecimal()}°C", sentAt));
    }

    [TelegramPostgreSqlFact]
    public async Task An_action_is_offered_then_confirmed_once_and_the_device_state_is_reported()
    {
        var (f, h) = await StartOfferAsync(); await using var _ = f;

        var offer = await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, "@fixture_bot turn off the living room lights", 300);

        Assert.Contains("Turn off", offer);
        Assert.Contains("Living room", offer);
        Assert.Empty(f.Home!.Sent);
        var buttons = f.Messages.Keyboards.Last();
        var done = await TapAsync(h, 301, buttons.MessageId, buttons.Buttons[0].CallbackData!);

        Assert.Contains("off", done);
        Assert.Contains("reports", done);
        Assert.Single(f.Home.Sent);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task The_same_confirmation_delivered_again_sends_nothing_more()
    {
        var (f, h) = await StartOfferAsync(); await using var _ = f;
        await AskAsync(f, h, "@fixture_bot Synthetic request", 310);
        var buttons = f.Messages.Keyboards.Last();

        await TapAsync(h, 311, buttons.MessageId, buttons.Buttons[0].CallbackData!);
        var again = await TapAsync(h, 312, buttons.MessageId, buttons.Buttons[0].CallbackData!);

        Assert.Contains("already", again);
        Assert.Single(f.Home!.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_garage_door_is_refused_in_the_group_with_the_place_to_do_it_and_nothing_is_offered()
    {
        var (f, h) = await StartOfferAsync(security: true); await using var _ = f;

        var text = await AskAsync(f, h, "@fixture_bot Synthetic request", 320);

        Assert.Contains("Chats in the web app", text);
        Assert.Empty(f.Messages.Keyboards);
        Assert.Empty(f.Home!.Sent);
        await using var db = f.OpenOperation();
        Assert.Equal(0, await db.HomeActionRecords.CountAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task A_device_that_does_not_confirm_the_change_is_reported_unknown_and_never_sent_again()
    {
        var (f, h) = await StartOfferAsync(); await using var _ = f;
        f.Home!.ReportsChange = false;
        await AskAsync(f, h, "@fixture_bot Synthetic request", 330);
        var buttons = f.Messages.Keyboards.Last();

        var text = await TapAsync(h, 331, buttons.MessageId, buttons.Buttons[0].CallbackData!);
        await TapAsync(h, 332, buttons.MessageId, buttons.Buttons[0].CallbackData!);

        Assert.Contains("unknown", text);
        Assert.Contains("will not be sent again", text);
        Assert.Single(f.Home.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task Cancelling_an_offer_sends_nothing_and_the_code_stops_working()
    {
        var (f, h) = await StartOfferAsync(); await using var _ = f;
        await AskAsync(f, h, "@fixture_bot Synthetic request", 340);
        var buttons = f.Messages.Keyboards.Last();

        var cancelled = await TapAsync(h, 341, buttons.MessageId, buttons.Buttons[1].CallbackData!);
        var late = await TapAsync(h, 342, buttons.MessageId, buttons.Buttons[0].CallbackData!);

        Assert.Contains("cancelled", cancelled);
        Assert.True(late.Length == 0 || late.Contains("not valid", StringComparison.OrdinalIgnoreCase) || late.Contains("cancelled", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(f.Home!.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_confirmation_for_an_offer_made_by_another_account_does_nothing()
    {
        var (f, h) = await StartOfferAsync(); await using var _ = f;
        await AskAsync(f, h, "@fixture_bot Synthetic request", 350);
        var buttons = f.Messages.Keyboards.Last();
        await using (var db = f.OpenOperation())
            await db.Database.ExecuteSqlRawAsync("UPDATE operation.home_action_offers SET \"UserId\" = {0}", Guid.NewGuid());

        var text = await TapAsync(h, 351, buttons.MessageId, buttons.Buttons[0].CallbackData!);

        Assert.Contains("not valid", text);
        Assert.Empty(f.Home!.Sent);
    }
}
