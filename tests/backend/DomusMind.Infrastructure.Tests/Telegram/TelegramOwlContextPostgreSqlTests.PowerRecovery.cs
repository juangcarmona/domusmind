using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramFamilyActionsPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramOwlContextPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Agenda_and_two_typed_list_offers_work_after_six_hours_offline_without_new_setup()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenConversationAsync(model);
        var f = scenario.Answers.Fixture;
        await using var db = f.Open();
        await scenario.Answers.SeedSources();
        var before = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        f.Clock.Now = f.Clock.Now.AddHours(6);
        var resumed = await RecoverAsync(scenario.Answers);
        var after = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        Assert.Equal("Verified", after.State);
        Assert.Equal(before.Generation, after.Generation);
        Assert.Equal(before.AttestedAtUtc, after.AttestedAtUtc);
        Assert.Contains("Cita compartida", await Reply(resumed, "/today@fixture_bot", 410));

        var weekly = await scenario.AddList("Weekly", "shopping");
        var party = await scenario.AddList("Party", "shopping");
        model.OfferShopping(f, "add", "Weekly", [new { name = "Milk" }]);
        await Reply(resumed, "@fixture_bot Synthetic request", 411);
        await ButtonReply(resumed, 412, "Añadir productos");
        model.OfferShopping(f, "add", "Party", [new { name = "Eggs" }]);
        await Reply(resumed, "@fixture_bot Synthetic request", 413);
        await ButtonReply(resumed, 414, "Añadir productos");
        Assert.Equal("Milk", Assert.Single(await scenario.Items(weekly)).Name.Value);
        Assert.Equal("Eggs", Assert.Single(await scenario.Items(party)).Name.Value);
        Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*)::integer AS \"Value\" FROM inbox.inbox_items").SingleAsync());
    }
}
