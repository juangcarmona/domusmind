using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Infrastructure.Persistence.Configurations.Chats;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramMemberHistoryTests
{
    [TelegramPostgreSqlFact]
    public async Task OnlyParticipantsSeeExchangesAndDeletionSurvivesRestore()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await TelegramAnswerHarness.CreateAsync(f);

        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var binding = await db.Set<TelegramIdentityBindingRecord>().SingleAsync();
        var turn = new TelegramConversationTurn
        {
            ExecutionId = Guid.NewGuid(), PairingId = pairing.Id, Generation = pairing.Generation,
            BindingId = binding.Id, BindingRevision = binding.Revision, MessageId = 4,
            Request = "When is lunch?", SentAtUtc = f.Clock.Now.UtcDateTime,
        };
        db.Add(turn);
        db.Add(new TelegramMemoryNotice { PairingId = pairing.Id, Generation = pairing.Generation, MessageId = 3 });
        turn.Answer = "At noon";
        db.Add(new TelegramConversationTurn
        {
            ExecutionId = Guid.NewGuid(), PairingId = pairing.Id, Generation = pairing.Generation - 1,
            BindingId = turn.BindingId, BindingRevision = 1, MessageId = 1, Request = "Earlier",
            SentAtUtc = turn.SentAtUtc,
        });
        db.Add(new TelegramRecentMessage
        {
            PairingId = pairing.Id, Generation = pairing.Generation, MessageId = 2,
            Body = "Ordinary message", SentAtUtc = turn.SentAtUtc,
        });
        await db.SaveChangesAsync();

        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.Null(await history.ReadAsync(f.FamilyId, f.MemberId, default));
        var view = Assert.IsType<TelegramMemberHistory.View>(await history.ReadAsync(f.FamilyId, f.ManagerId, default));
        Assert.True(view.CanDelete);
        Assert.Equal("At noon", Assert.Single(view.Exchanges).Answer);
        Assert.False(await history.DeleteAsync(f.FamilyId, f.MemberId, pairing.Id, pairing.Generation, default));
        Assert.False(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Generation - 1, default));
        Assert.True(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Generation, default));
        Assert.Empty(await db.Set<TelegramConversationTurn>().ToListAsync());
        Assert.Empty(await db.Set<TelegramRecentMessage>().ToListAsync());
        Assert.True(await db.Set<TelegramPairingRecord>().AnyAsync());
        Assert.True(await db.Set<TelegramMemoryNotice>().AnyAsync());

        db.ChangeTracker.Clear();
        db.Add(turn);
        await db.SaveChangesAsync();
        var later = new TelegramConversationTurn
        {
            ExecutionId = Guid.NewGuid(), PairingId = pairing.Id, Generation = pairing.Generation,
            BindingId = binding.Id, BindingRevision = 1, MessageId = 8, Request = "New question",
            SentAtUtc = turn.SentAtUtc,
        };
        db.Add(later);
        await db.SaveChangesAsync();
        await history.ReconcileAsync(default);
        Assert.Equal(later.Request, (await db.Set<TelegramConversationTurn>().SingleAsync()).Request);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM user_family_access WHERE user_id = {f.ManagerId} AND family_id = {f.FamilyId}");
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => history.ReadAsync(f.FamilyId, f.ManagerId, default));
    }

    [TelegramPostgreSqlFact]
    public async Task AChildCanReadAndOnlyADisclosedChildConversationOpensToAManager()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        var binding = await f.Bind(f.MemberId);
        f.Stream.Snapshot = new(true, 1);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var turn = new TelegramConversationTurn
        {
            ExecutionId = Guid.NewGuid(), PairingId = pairing.Id, Generation = pairing.Generation,
            BindingId = binding, BindingRevision = 1, MessageId = 4,
            Request = "Is the library open?", SentAtUtc = f.Clock.Now.UtcDateTime,
        };
        db.Add(turn);
        await db.SaveChangesAsync();
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.Null(await history.ReadAsync(f.FamilyId, f.ManagerId, default));
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Child' WHERE auth_user_id = {f.MemberId}");
        Assert.Null(await history.ReadAsync(f.FamilyId, f.ManagerId, default));
        Assert.False(await history.DeleteAsync(f.FamilyId, f.MemberId, pairing.Id, pairing.Generation, default));

        var memory = new TelegramConversationMemory(db, f.Clock, scope.ServiceProvider.GetRequiredService<IHouseholdReader>());
        var execution = new TelegramExecutionRecord
        {
            Id = Guid.NewGuid(), FamilyId = f.FamilyId, ChatId = pairing.ChatId, PairingId = pairing.Id,
            PairingGeneration = pairing.Generation, BindingId = binding, BindingRevision = 1,
        };
        var notice = await memory.AnnounceAsync(execution, f.Messages, default);
        Assert.NotNull(notice);
        Assert.Contains(binding, notice.DisclosedChildren!);
        var message = new TelegramOriginalText(pairing.ChatId, TelegramDatabaseFixture.HumanId, 20,
            f.Clock.Now.UtcDateTime, "Can we go on Friday?", null, true);
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            await memory.CaptureAsync(pairing.BotId, pairing.EvidenceEpoch, message, execution, notice, default);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        var child = await history.ReadAsync(f.FamilyId, f.MemberId, default);
        Assert.False(child!.CanDelete);
        Assert.Equal(2, child.Exchanges.Length);
        Assert.True(child.ManagersCanRead);
        var manager = await history.ReadAsync(f.FamilyId, f.ManagerId, default);
        Assert.True(manager!.CanDelete);
        Assert.Equal(message.Text, Assert.Single(manager.Exchanges).Request);
        Assert.True(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Generation, default));
    }
}
