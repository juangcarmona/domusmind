using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramSetupPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task The_group_where_the_bot_was_just_added_is_proposed_by_its_name_and_links_nothing()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        f.Bot.Unknown.Add(FakeTelegramSetupHints.Configured);
        Assert.Null((await f.Query(new GetTelegramSetupQuery(f.FamilyId, f.ManagerId))).SuggestedChatId);

        f.Hints.ObserveGroup(-100777);
        var setup = await f.Query(new GetTelegramSetupQuery(f.FamilyId, f.ManagerId));

        Assert.Equal(("-100777", "Private fixture"), (setup.SuggestedChatId, setup.SuggestedChatTitle));
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramPairingRecord>().ToListAsync());
        Assert.Empty(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_configured_group_that_no_longer_exists_does_not_look_like_a_failure()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        f.Bot.Unknown.Add(FakeTelegramSetupHints.Configured);

        var setup = await f.Query(new GetTelegramSetupQuery(f.FamilyId, f.ManagerId));

        Assert.Equal("fixture_bot", setup.BotUsername);
        Assert.NotEqual("telegram_unavailable", setup.Problem);
    }

    [TelegramPostgreSqlFact]
    public async Task Only_a_manager_gets_the_suggestion_and_the_missing_administrator_role_is_told()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        f.Bot.IsAdmin = false;

        var setup = await f.Query(new GetTelegramSetupQuery(f.FamilyId, f.ManagerId));

        Assert.False(setup.BotAdministrator);
        Assert.Equal("bot_administrator_required", setup.Problem);
        Assert.Null((await f.Query(new GetTelegramSetupQuery(f.FamilyId, f.MemberId))).SuggestedChatId);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Query(new GetTelegramSetupQuery(f.FamilyId, Guid.NewGuid())));
    }
}
