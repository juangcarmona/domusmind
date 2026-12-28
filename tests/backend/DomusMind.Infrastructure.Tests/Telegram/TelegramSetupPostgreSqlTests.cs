using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramSetupPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task ManagerSeesOnlySharedResourceLabelsAndCandidateNeverCreatesPairingOrAuthority()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var before = await f.Query(new GetTelegramSetupQuery(f.FamilyId, f.ManagerId));
        Assert.Equal("fixture_bot", before.BotUsername); Assert.NotNull(before.SuggestedChatId);
        Assert.True(before.BotAdministrator); Assert.False(before.ReceiverConnected);
        await using (var db = f.Open()) Assert.Empty(await db.Set<TelegramPairingRecord>().ToListAsync());
        await TelegramAnswerHarness.CreateAsync(f);
        var setup = await f.Query(new GetTelegramSetupQuery(f.FamilyId, f.ManagerId));
        Assert.Contains(setup.Resources, x => x.Label == "Cita compartida");
        Assert.Contains(setup.Resources, x => x.Label == "Tarea compartida");
        Assert.Contains(setup.Resources, x => x.Label == "Compra compartida");
        Assert.Contains(setup.Resources, x => x.Label == "Área compartida");
        Assert.DoesNotContain(setup.Resources, x => x.Label.Contains("SENTINEL")); Assert.True(setup.ReceiverConnected);
        Assert.Equal(0, f.Assistant.Calls); Assert.Empty(f.Messages.Sent);
    }
    [TelegramPostgreSqlFact]
    public async Task IndividualCannotReadManagerResourcePickerOrCandidateAndAdminReadinessHasNoAudiencePrerequisite()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); f.Bot.IsAdmin = false;
        var setup = await f.Query(new GetTelegramSetupQuery(f.FamilyId, f.ManagerId));
        Assert.False(setup.BotAdministrator); Assert.Equal("bot_administrator_required", setup.Problem);
        var member = await f.Query(new GetTelegramSetupQuery(f.FamilyId, f.MemberId));
        Assert.Empty(member.Resources); Assert.Null(member.SuggestedChatId);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Query(new GetTelegramSetupQuery(f.FamilyId, Guid.NewGuid())));
    }
}
