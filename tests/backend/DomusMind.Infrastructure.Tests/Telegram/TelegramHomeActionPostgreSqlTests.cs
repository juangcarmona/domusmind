using System.Text.RegularExpressions;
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
    private static string CodeIn(string text) => Regex.Match(text, "confirm home action ([0-9a-f]{16})").Groups[1].Value;

    [TelegramPostgreSqlFact]
    public async Task An_action_is_offered_then_confirmed_once_and_the_device_state_is_reported()
    {
        var (f, h) = await TelegramHomeReadPostgreSqlTests.StartAsync(); await using var _ = f;

        var offer = await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, "@fixture_bot turn off the living room lights", 300);

        Assert.Contains("Turn off", offer);
        Assert.Contains("Living room", offer);
        Assert.Empty(f.Home!.Sent);
        var code = CodeIn(offer);
        Assert.NotEmpty(code);

        var done = await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, $"@fixture_bot confirm home action {code}", 301);

        Assert.Contains("off", done);
        Assert.Contains("reports", done);
        Assert.Single(f.Home.Sent);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task The_same_confirmation_delivered_again_sends_nothing_more()
    {
        var (f, h) = await TelegramHomeReadPostgreSqlTests.StartAsync(); await using var _ = f;
        var code = CodeIn(await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, "@fixture_bot turn off the living room lights", 310));

        await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, $"@fixture_bot confirm home action {code}", 311);
        var again = await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, $"@fixture_bot confirm home action {code}", 312);

        Assert.Contains("already", again);
        Assert.Single(f.Home!.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_garage_door_is_refused_in_the_group_with_the_place_to_do_it_and_nothing_is_offered()
    {
        var (f, h) = await TelegramHomeReadPostgreSqlTests.StartAsync(); await using var _ = f;

        var text = await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, "@fixture_bot open the garage door", 320);

        Assert.Contains("Chats in the web app", text);
        Assert.DoesNotContain("confirm home action", text);
        Assert.Empty(f.Home!.Sent);
        await using var db = f.OpenOperation();
        Assert.Equal(0, await db.HomeActionRecords.CountAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task A_device_that_does_not_confirm_the_change_is_reported_unknown_and_never_sent_again()
    {
        var (f, h) = await TelegramHomeReadPostgreSqlTests.StartAsync(); await using var _ = f;
        f.Home!.ReportsChange = false;
        var code = CodeIn(await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, "@fixture_bot turn off the living room lights", 330));

        var text = await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, $"@fixture_bot confirm home action {code}", 331);
        await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, $"@fixture_bot confirm home action {code}", 332);

        Assert.Contains("unknown", text);
        Assert.Contains("will not be sent again", text);
        Assert.Single(f.Home.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task Cancelling_an_offer_sends_nothing_and_the_code_stops_working()
    {
        var (f, h) = await TelegramHomeReadPostgreSqlTests.StartAsync(); await using var _ = f;
        var code = CodeIn(await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, "@fixture_bot turn off the living room lights", 340));

        var cancelled = await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, $"@fixture_bot cancel home action {code}", 341);
        var late = await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, $"@fixture_bot confirm home action {code}", 342);

        Assert.Contains("cancelled", cancelled);
        Assert.Contains("not valid", late);
        Assert.Empty(f.Home!.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_confirmation_for_an_offer_made_by_another_account_does_nothing()
    {
        var (f, h) = await TelegramHomeReadPostgreSqlTests.StartAsync(); await using var _ = f;
        var code = CodeIn(await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, "@fixture_bot turn off the living room lights", 350));
        await using (var db = f.OpenOperation())
            await db.Database.ExecuteSqlRawAsync("UPDATE operation.home_action_offers SET \"UserId\" = {0}", Guid.NewGuid());

        var text = await TelegramHomeReadPostgreSqlTests.AskAsync(f, h, $"@fixture_bot confirm home action {code}", 351);

        Assert.Contains("not valid", text);
        Assert.Empty(f.Home!.Sent);
    }
}
