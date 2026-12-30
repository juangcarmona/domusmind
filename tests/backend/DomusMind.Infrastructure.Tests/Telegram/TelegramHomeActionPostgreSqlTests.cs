using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramHomeReadPostgreSqlTests;
using DomusMind.Modules.Operation;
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
