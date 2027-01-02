using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Infrastructure.Persistence.Configurations.Chats;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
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
        Assert.False(await history.DeleteAsync(f.FamilyId, f.MemberId, pairing.Id, pairing.Revision, default));
        Assert.False(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Revision - 1, default));
        Assert.True(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Revision, default));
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
        Assert.Empty((await history.ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);
        Assert.False(await history.DeleteAsync(f.FamilyId, f.MemberId, pairing.Id, pairing.Revision, default));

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
        Assert.False(await history.DeleteAsync(f.FamilyId, f.MemberId, pairing.Id, pairing.Revision, default));
        Assert.Equal(2, await db.Set<TelegramConversationTurn>().CountAsync());
        var manager = await history.ReadAsync(f.FamilyId, f.ManagerId, default);
        Assert.True(manager!.CanDelete);
        Assert.Equal(message.Text, Assert.Single(manager.Exchanges).Request);
        Assert.True(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Revision, default));
    }

    [TelegramPostgreSqlFact]
    public async Task DisconnectByAnOutsideManagerDoesNotDeleteConversation()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        var binding = await f.Bind(f.MemberId);
        f.Stream.Snapshot = new(true, 1);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var turn = Turn(pairing, binding, 10);
        turn.AuthorPersonId = (await db.Set<TelegramIdentityBindingRecord>().SingleAsync()).PersonId;
        db.Add(turn);
        db.Add(new TelegramRecentMessage
        {
            PairingId = pairing.Id, Generation = pairing.Generation, MessageId = 11, Body = "Lunch",
            SentAtUtc = f.Clock.Now.UtcDateTime,
        });
        await db.SaveChangesAsync();
        await f.Send(new DisconnectTelegramGroupCommand(f.FamilyId, f.ManagerId));
        Assert.Equal(1, await db.Set<TelegramConversationTurn>().CountAsync());
        Assert.Equal(1, await db.Set<TelegramRecentMessage>().CountAsync());
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        var memory = new TelegramConversationMemory(db, f.Clock, scope.ServiceProvider.GetRequiredService<IHouseholdReader>());
        await memory.ClearAsync(pairing.BotId, pairing.ChatId, false, [TelegramDatabaseFixture.HumanId], default);
        await f.Pair();
        var replacement = await f.Bind(f.MemberId);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [replacement]));
        Assert.Empty((await history.ReadAsync(f.FamilyId, f.MemberId, default))!.Exchanges);
        f.Clock.Now += TimeSpan.FromDays(91);
        await TelegramIdentityRetention.PurgeAsync(db, f.Clock.Now.UtcDateTime, default);
        Assert.Empty((await history.ReadAsync(f.FamilyId, f.MemberId, default))!.Exchanges);
        Assert.Null(await history.ReadAsync(f.FamilyId, f.ManagerId, default));
    }

    [TelegramPostgreSqlFact]
    public async Task ReplayingDeletionCannotRemoveNewExchanges()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var binding = await db.Set<TelegramIdentityBindingRecord>().SingleAsync();
        db.Add(Turn(pairing, binding.Id, 10));
        await db.SaveChangesAsync();
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        var view = await history.ReadAsync(f.FamilyId, f.ManagerId, default);
        Assert.True(await history.DeleteAsync(f.FamilyId, f.ManagerId, view!.PairingId!.Value, view.Revision, default));
        db.Add(Turn(pairing, binding.Id, 20));
        await db.SaveChangesAsync();
        Assert.False(await history.DeleteAsync(f.FamilyId, f.ManagerId, view.PairingId!.Value, view.Revision, default));
        Assert.Equal(20, (await db.Set<TelegramConversationTurn>().SingleAsync()).MessageId);
    }

    [TelegramPostgreSqlFact]
    public async Task ReattestationKeepsEarlierExchangesOnlyForContinuingParticipants()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services => services.AddScoped<TelegramConversationMemory>());
        await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var binding = await db.Set<TelegramIdentityBindingRecord>().SingleAsync();
        db.Add(Turn(pairing, binding.Id, 10));
        await db.SaveChangesAsync();
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding.Id]));
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.Single((await history.ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);

        var newcomer = await f.Bind(f.MemberId, TelegramDatabaseFixture.HumanId + 1);
        f.Bot.Count = 3;
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding.Id, newcomer]));
        Assert.Single((await history.ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);
        Assert.Empty((await history.ReadAsync(f.FamilyId, f.MemberId, default))!.Exchanges);
        var rejoined = System.Text.Json.JsonSerializer.SerializeToElement(new
        {
            update_id = 100,
            message = new
            {
                chat = new { id = pairing.ChatId },
                new_chat_members = new[] { new { id = TelegramDatabaseFixture.HumanId } },
            },
        });
        var update = Assert.Single(TelegramConversationIngress.Normalize([rejoined], new(pairing.BotId, "fixture_bot")));
        var lease = await db.Set<TelegramStreamRecord>().SingleAsync();
        await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(
            new(pairing.BotId, "fixture_bot"), lease.OwnerId, lease.Epoch, [update], default);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding.Id, newcomer]));
        Assert.Empty((await history.ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);
    }

    [TelegramPostgreSqlFact]
    public async Task ManagerMayEraseChildOnlyHistoryWithoutReadingUndisclosedExchanges()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        var binding = await f.Bind(f.MemberId);
        f.Stream.Snapshot = new(true, 1);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Child' WHERE auth_user_id = {f.MemberId}");
        db.Add(Turn(pairing, binding, 10));
        db.Add(new TelegramMemoryNotice { PairingId = pairing.Id, Generation = pairing.Generation, MessageId = 3 });
        await db.SaveChangesAsync();
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        var view = await history.ReadAsync(f.FamilyId, f.ManagerId, default);
        Assert.True(view!.CanDelete);
        Assert.Empty(view.Exchanges);
        Assert.True(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Revision, default));
        Assert.Empty(await db.Set<TelegramConversationTurn>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task OrdinaryMessagesWaitForRenewedChildDisclosure()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        db.Add(new TelegramMemoryNotice
        {
            PairingId = pairing.Id, Generation = pairing.Generation, MessageId = 3, DisclosedChildren = [],
        });
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Child' WHERE auth_user_id = {f.ManagerId}");
        await using var scope = f.Services.CreateAsyncScope();
        var memory = new TelegramConversationMemory(db, f.Clock, scope.ServiceProvider.GetRequiredService<IHouseholdReader>());
        var ordinary = new TelegramOriginalText(pairing.ChatId, TelegramDatabaseFixture.HumanId, 20,
            f.Clock.Now.UtcDateTime, "Let's meet on Friday", null, false);
        await using var tx = await db.Database.BeginTransactionAsync();
        await memory.CaptureAsync(pairing.BotId, pairing.EvidenceEpoch, ordinary, null, null, default);
        await tx.CommitAsync();
        Assert.Empty(await db.Set<TelegramRecentMessage>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task DeletingRecentMessagesCancelsAPreparedReply()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services =>
        {
            model.Register(services);
            services.AddScoped<TelegramConversationMemory>();
        });
        var harness = await TelegramAnswerHarness.CreateAsync(f, inference: true);
        var read = false;
        model.UseTool(f, TelegramToolNames.ReadRecentMessages, new { reference = "other" }, observe: result =>
        {
            Assert.Contains("Lunch at noon", result.Output);
            Assert.Equal(TelegramToolNames.ReadRecentMessages, result.Evidence!.Tool);
            read = true;
        });
        var invoke = model.Script!;
        model.Script = (input, ct) =>
        {
            Assert.Empty(input.RecentExchange!);
            Assert.False(input.GroupMessagesSinceExchange);
            return invoke(input, ct);
        };
        var id = await harness.Mention("@fixture_bot What did we agree?", 560);
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        db.Add(new TelegramRecentMessage
        {
            PairingId = pairing.Id, Generation = pairing.Generation, MessageId = 1, Body = "Lunch at noon",
            SentAtUtc = f.Clock.Now.UtcDateTime,
        });
        await db.SaveChangesAsync();
        Assert.True(await harness.Produce(id));
        Assert.True(read);
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.True(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Revision, default));
        await harness.Deliver(id);
        Assert.DoesNotContain(f.Messages.Sent, message => message.Text.Contains("Lunch at noon"));
    }

    [TelegramPostgreSqlFact]
    public async Task RevocationCleanupCannotCascadeIntoHistory()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        var binding = await f.Bind(f.MemberId);
        f.Stream.Snapshot = new(true, 1);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var db = f.Open();
        db.Add(Turn(await db.Set<TelegramPairingRecord>().SingleAsync(), binding, 10));
        await db.SaveChangesAsync();
        await f.Send(new DisconnectTelegramGroupCommand(f.FamilyId, f.ManagerId));
        await TelegramIdentityRetention.PurgeAsync(db, f.Clock.Now.UtcDateTime.AddDays(91), default);
        Assert.Empty(await db.Set<TelegramIdentityBindingRecord>().ToListAsync());
        Assert.Single(await db.Set<TelegramConversationTurn>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task AManagerCannotReadBeforeAChildRejoins()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        var binding = await f.Bind(f.MemberId);
        f.Stream.Snapshot = new(true, 1);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var db = f.Open();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Child' WHERE auth_user_id = {f.MemberId}");
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var old = Turn(pairing, binding, 10);
        old.DisclosedChildren = [binding];
        db.Add(old);
        await db.SaveChangesAsync();
        await using var scope = f.Services.CreateAsyncScope();
        var memory = new TelegramConversationMemory(db, f.Clock, scope.ServiceProvider.GetRequiredService<IHouseholdReader>());
        await memory.ClearAsync(pairing.BotId, pairing.ChatId, false, [TelegramDatabaseFixture.HumanId], default);
        await db.Set<TelegramPairingRecord>().ExecuteUpdateAsync(set => set.SetProperty(x => x.State, "Paused")
            .SetProperty(x => x.Generation, x => x.Generation + 1), default);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await db.Entry(pairing).ReloadAsync();
        var next = Turn(pairing, binding, 20);
        next.DisclosedChildren = [binding];
        db.Add(next);
        db.Add(new TelegramMemoryNotice
        {
            PairingId = pairing.Id, Generation = pairing.Generation, MessageId = 19, DisclosedChildren = [binding],
        });
        await db.SaveChangesAsync();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.Single((await history.ReadAsync(f.FamilyId, f.MemberId, default))!.Exchanges);
        Assert.Single((await history.ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);
    }

    [TelegramPostgreSqlFact]
    public async Task PromotionDoesNotInterruptParticipation()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services => services.AddScoped<TelegramConversationMemory>());
        var harness = await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var binding = await db.Set<TelegramIdentityBindingRecord>().SingleAsync();
        db.Add(Turn(pairing, binding.Id, 10));
        await db.SaveChangesAsync();
        var user = new { id = binding.TelegramUserId };
        var update = System.Text.Json.JsonSerializer.SerializeToElement(new
        {
            update_id = 100,
            chat_member = new
            {
                chat = new { id = pairing.ChatId },
                old_chat_member = new { user, status = "member" },
                new_chat_member = new { user, status = "administrator" },
            },
        });
        await using var scope = f.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(
            new(pairing.BotId, "fixture_bot"), harness.Lease.OwnerId, harness.Lease.Epoch,
            TelegramConversationIngress.Normalize([update], new(pairing.BotId, "fixture_bot")), default);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding.Id]));
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.Single((await history.ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);
    }

    [TelegramPostgreSqlFact]
    public async Task LegacyAuthorCanReadOwnEarlierQuestionsWithoutOpeningAnUnknownAudience()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services => services.AddScoped<TelegramConversationMemory>());
        var harness = await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var binding = await db.Set<TelegramIdentityBindingRecord>().SingleAsync();
        db.Add(Turn(pairing, binding.Id, 10));
        db.Add(Turn(pairing, Guid.NewGuid(), 11));
        await db.SaveChangesAsync();
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding.Id]));
        await db.Set<TelegramIdentityBindingRecord>().ExecuteUpdateAsync(set => set.SetProperty(x => x.HistoryStartGeneration, (long?)null));
        await using var scope = f.Services.CreateAsyncScope();
        await PromoteAsync(f, harness.Lease, binding.TelegramUserId);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding.Id]));
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.Single((await history.ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);
    }

    [TelegramPostgreSqlFact]
    public async Task BotDepartureSurvivesRestoringTheOldHistory()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services => services.AddScoped<TelegramConversationMemory>());
        var harness = await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var binding = await db.Set<TelegramIdentityBindingRecord>().SingleAsync();
        var old = Turn(pairing, binding.Id, 10);
        db.Add(old);
        await db.SaveChangesAsync();
        await using var scope = f.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(
            new(pairing.BotId, "fixture_bot"), harness.Lease.OwnerId, harness.Lease.Epoch,
            [new(100, pairing.ChatId, null, BotLeft: true)], default);
        Assert.Empty(await db.Set<TelegramConversationTurn>().ToListAsync());
        db.ChangeTracker.Clear();
        db.Add(old);
        await db.SaveChangesAsync();
        await scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>().ReconcileAsync(default);
        Assert.Empty(await db.Set<TelegramConversationTurn>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task DeletedHistoryCancelsAReplyWithoutTools()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services =>
        {
            model.Register(services);
            services.AddScoped<TelegramConversationMemory>();
        });
        var harness = await TelegramAnswerHarness.CreateAsync(f, inference: true);
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var binding = await db.Set<TelegramIdentityBindingRecord>().SingleAsync();
        db.Add(Turn(pairing, binding.Id, 1));
        await db.SaveChangesAsync();
        model.Script = (input, _) => Task.FromResult<TelegramPlanningReply?>(new(Assert.Single(input.RecentExchange!).Answer, []));
        var id = await harness.Mention("@fixture_bot What did we agree?", 560);
        Assert.True(await harness.Produce(id));
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.True(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Revision, default));
        await harness.Deliver(id);
        Assert.DoesNotContain(f.Messages.Sent, message => message.Text.Contains("Noon"));
    }

    [TelegramPostgreSqlFact]
    public async Task AnUncertainNoticeIsNotRepeatedAndDoesNotEnableStorage()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services => services.AddScoped<TelegramConversationMemory>());
        var harness = await TelegramAnswerHarness.CreateAsync(f);
        f.Messages.Result = new("Uncertain", "acknowledgement_lost");
        await harness.Mention("@fixture_bot First question", 560);
        await harness.Mention("@fixture_bot Second question", 561);
        Assert.Single(f.Messages.Sent);
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramConversationTurn>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task ASecondChildPeriodRequiresANewNotice()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        var binding = await f.Bind(f.MemberId);
        f.Stream.Snapshot = new(true, 1);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Child' WHERE auth_user_id = {f.MemberId}");
        var turn = Turn(pairing, binding, 10);
        turn.DisclosedChildren = [binding];
        db.Add(turn);
        db.Add(new TelegramMemoryNotice
        {
            PairingId = pairing.Id, Generation = pairing.Generation, MessageId = 9, DisclosedChildren = [binding],
        });
        await db.SaveChangesAsync();
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.Single((await history.ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Adult' WHERE auth_user_id = {f.MemberId}");
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Child' WHERE auth_user_id = {f.MemberId}");
        Assert.Empty((await history.ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);
    }

    [TelegramPostgreSqlFact]
    public async Task ReattestationPreservesTheManagersDisclosedExchangesBeforeTheNextMessage()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        var binding = await f.Bind(f.MemberId);
        f.Stream.Snapshot = new(true, 1);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Child' WHERE auth_user_id = {f.MemberId}");
        var turn = Turn(pairing, binding, 10);
        turn.DisclosedChildren = [binding];
        db.Add(turn);
        db.Add(new TelegramMemoryNotice
        {
            PairingId = pairing.Id, Generation = pairing.Generation, MessageId = 9, DisclosedChildren = [binding],
        });
        await db.SaveChangesAsync();
        await db.Set<TelegramIdentityBindingRecord>().ExecuteUpdateAsync(set => set.SetProperty(x => x.HistoryStartGeneration, (long?)null));
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.Single((await history.ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);
    }

    [TelegramPostgreSqlFact]
    public async Task DisconnectLeavesAnAuthorizedWayToEraseWithoutReading()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services => services.AddScoped<TelegramConversationMemory>());
        await f.Pair();
        await using var receiver = f.Services.CreateAsyncScope();
        var lease = (await receiver.ServiceProvider.GetRequiredService<TelegramStreamStore>()
            .AcquireAsync(TelegramDatabaseFixture.BotId, f.Process.Id, default))!;
        var binding = await f.Bind(f.MemberId);
        f.Stream.Snapshot = new(true, lease.Epoch);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        db.Add(Turn(pairing, binding, 10));
        await db.SaveChangesAsync();
        await PromoteAsync(f, lease, TelegramDatabaseFixture.HumanId);
        await f.Send(new DisconnectTelegramGroupCommand(f.FamilyId, f.ManagerId));
        await db.Entry(pairing).ReloadAsync();
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.Null(await history.ReadAsync(f.FamilyId, f.ManagerId, default));
        var view = await history.ReadAsync(f.FamilyId, f.MemberId, default);
        Assert.Empty(view!.Exchanges);
        var disconnected = Assert.Single(view.DisconnectedConversations);
        Assert.Equal(pairing.Id, disconnected.PairingId);
        Assert.False(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Revision, default));
        await TelegramIdentityRetention.PurgeAsync(db, f.Clock.Now.UtcDateTime.AddDays(91), default);
        Assert.True(await history.DeleteAsync(f.FamilyId, f.MemberId, pairing.Id, pairing.Revision, default));
        Assert.Empty(await db.Set<TelegramConversationTurn>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task ACommittedPurchaseStillDeliversUndoAfterHistoryDeletion()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await TelegramShoppingPostgreSqlTests.ShoppingScenario.CreateAsync(configure: services =>
        {
            model.Register(services);
            services.AddScoped<TelegramConversationMemory>();
            services.AddScoped<TelegramFamilyActionPlanning>();
        }, enableLegacyApproval: false, inference: true);
        var harness = scenario.Answers;
        var f = harness.Fixture;
        await TelegramFamilyActionsPostgreSqlTests.EnableAgendaActionsAsync(f);
        var list = await scenario.AddList("Weekly", "shopping");
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var binding = await db.Set<TelegramIdentityBindingRecord>().SingleAsync(x => x.UserId == f.ManagerId);
        db.Add(Turn(pairing, binding.Id, 1));
        await db.SaveChangesAsync();
        model.OfferShopping(f, "add", "Weekly", [new { name = "Milk" }]);
        var id = await harness.Mention("@fixture_bot Add milk to Weekly", 560);
        Assert.True(await harness.Produce(id));
        Assert.Single(await scenario.Items(list));
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.True(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Revision, default));
        await harness.Deliver(id);
        Assert.Contains("Milk", f.Messages.Sent.Last().Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(f.Messages.Keyboards.Last().Buttons, button => button.Text.Contains("Deshacer"));
    }

    [TelegramPostgreSqlFact]
    public async Task AChildRoleChangeInvalidatesAConfirmedNoticeBeforeCapture()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        var binding = await f.Bind(f.MemberId);
        f.Stream.Snapshot = new(true, 1);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Child' WHERE auth_user_id = {f.MemberId}");
        await using var scope = f.Services.CreateAsyncScope();
        var memory = new TelegramConversationMemory(db, f.Clock, scope.ServiceProvider.GetRequiredService<IHouseholdReader>());
        var execution = new TelegramExecutionRecord
        {
            Id = Guid.NewGuid(), FamilyId = f.FamilyId, ChatId = pairing.ChatId, PairingId = pairing.Id,
            PairingGeneration = pairing.Generation, BindingId = binding, BindingRevision = 1,
        };
        var announced = await memory.AnnounceAsync(execution, f.Messages, default);
        Assert.NotNull(announced);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Adult' WHERE auth_user_id = {f.MemberId}");
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Child' WHERE auth_user_id = {f.MemberId}");
        var message = new TelegramOriginalText(pairing.ChatId, TelegramDatabaseFixture.HumanId, 20,
            f.Clock.Now.UtcDateTime, "Can we go on Friday?", null, true);
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            await memory.CaptureAsync(pairing.BotId, pairing.EvidenceEpoch, message, execution, announced, default);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        Assert.Empty(await db.Set<TelegramConversationTurn>().ToListAsync());
        Assert.Empty((await scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>()
            .ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);
        Assert.NotNull(await memory.AnnounceAsync(execution, f.Messages, default));
        Assert.Equal(2, f.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task LegacyDisclosureBeforeTheCurrentEntryIsNotEvidenceForAManager()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        var binding = await f.Bind(f.MemberId);
        f.Stream.Snapshot = new(true, 1);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var db = f.Open();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE family.family_members SET role = 'Child' WHERE auth_user_id = {f.MemberId}");
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var earlier = Turn(pairing, Guid.NewGuid(), 10);
        earlier.DisclosedChildren = [binding];
        db.Add(earlier);
        await db.SaveChangesAsync();
        // A pre-migration departure and return left the binding unchanged and advanced the generation.
        await db.Set<TelegramPairingRecord>().ExecuteUpdateAsync(set => set.SetProperty(x => x.Generation, x => x.Generation + 2));
        await db.Set<TelegramIdentityBindingRecord>().ExecuteUpdateAsync(set => set.SetProperty(x => x.HistoryStartGeneration, (long?)null));
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var scope = f.Services.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        Assert.Empty((await history.ReadAsync(f.FamilyId, f.ManagerId, default))!.Exchanges);
    }

    [TelegramPostgreSqlFact]
    public Task AContinuingAdultCanEraseAfterAnotherMemberLeavesDuringPause() =>
        EraseAfterMemberReturnsAsync(reverify: false);

    [TelegramPostgreSqlFact]
    public Task AContinuingAdultCanEraseAfterAnIncompleteReverification() =>
        EraseAfterMemberReturnsAsync(reverify: true);

    [TelegramPostgreSqlFact]
    public Task MigratedAdultCanEraseAfterAnIncompleteReverification() =>
        EraseAfterMemberReturnsAsync(reverify: true, migrate: true);

    [TelegramPostgreSqlFact]
    public Task BothReturningAdultsCanEraseAfterDisconnectingBeforeReverification() =>
        EraseAfterMemberReturnsAsync(reverify: false, bothReturn: true);

    private static async Task EraseAfterMemberReturnsAsync(bool reverify, bool migrate = false, bool bothReturn = false)
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services => services.AddScoped<TelegramConversationMemory>());
        var harness = await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        var first = await db.Set<TelegramIdentityBindingRecord>().SingleAsync();
        var second = await f.Bind(f.MemberId, TelegramDatabaseFixture.HumanId + 1);
        f.Bot.Count = 3;
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [first.Id, second]));
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        db.Add(Turn(pairing, first.Id, 10));
        await db.SaveChangesAsync();
        if (migrate)
        {
            var migrator = db.GetService<IMigrator>();
            var previous = db.Database.GetMigrations().TakeWhile(name => !name.EndsWith("_TelegramMemberHistory")).Last();
            await migrator.MigrateAsync(previous);
            await migrator.MigrateAsync();
            await db.Entry(first).ReloadAsync();
            Assert.Null(first.HistoryStartGeneration);
        }
        var changed = bothReturn ? new[] { first.TelegramUserId, TelegramDatabaseFixture.HumanId + 1 }
            : new[] { TelegramDatabaseFixture.HumanId + 1 };
        await using var scope = f.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(
            new(pairing.BotId, "fixture_bot"), harness.Lease.OwnerId, harness.Lease.Epoch,
            [new(100, pairing.ChatId, null, ChangedMembers: changed),
             new(101, pairing.ChatId, null, ChangedMembers: changed)], default);
        if (reverify)
        {
            var result = await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [first.Id]));
            Assert.Equal(("Paused", "audience_changed"), (result.State, result.Reason));
            var verifiedRoster = pairing.AttestedBindingIdsJson;
            await db.Entry(pairing).ReloadAsync();
            Assert.Equal(verifiedRoster, pairing.AttestedBindingIdsJson);
        }
        await f.Send(new DisconnectTelegramGroupCommand(f.FamilyId, f.ManagerId));
        await db.Entry(pairing).ReloadAsync();
        var history = scope.ServiceProvider.GetRequiredService<TelegramMemberHistory>();
        var other = await history.ReadAsync(f.FamilyId, f.MemberId, default);
        if (bothReturn)
        {
            Assert.NotNull(other);
            Assert.Empty(other.Exchanges);
            Assert.Equal(pairing.Id, Assert.Single(other.DisconnectedConversations).PairingId);
        }
        else
        {
            Assert.Null(other);
            Assert.False(await history.DeleteAsync(f.FamilyId, f.MemberId, pairing.Id, pairing.Revision, default));
        }
        var view = await history.ReadAsync(f.FamilyId, f.ManagerId, default);
        Assert.NotNull(view);
        Assert.Empty(view.Exchanges);
        Assert.Equal(pairing.Id, Assert.Single(view.DisconnectedConversations).PairingId);
        Assert.True(await history.DeleteAsync(f.FamilyId, f.ManagerId, pairing.Id, pairing.Revision, default));
        Assert.Empty(await db.Set<TelegramConversationTurn>().ToListAsync());
    }

    private static async Task PromoteAsync(TelegramDatabaseFixture f, TelegramStreamRecord lease, long userId)
    {
        var user = new { id = userId };
        var update = System.Text.Json.JsonSerializer.SerializeToElement(new
        {
            update_id = 100,
            chat_member = new
            {
                chat = new { id = TelegramDatabaseFixture.ChatId },
                old_chat_member = new { user, status = "member" },
                new_chat_member = new { user, status = "administrator" },
            },
        });
        await using var scope = f.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(
            new(lease.BotId, "fixture_bot"), lease.OwnerId, lease.Epoch,
            TelegramConversationIngress.Normalize([update], new(lease.BotId, "fixture_bot")), default);
    }

    private static TelegramConversationTurn Turn(TelegramPairingRecord pairing, Guid binding, long messageId) => new()
    {
        ExecutionId = Guid.NewGuid(), PairingId = pairing.Id, Generation = pairing.Generation,
        FamilyId = pairing.FamilyId, BotId = pairing.BotId, ChatId = pairing.ChatId,
        BindingId = binding, BindingRevision = 1, MessageId = messageId, Request = "Lunch?",
        Answer = "Noon", SentAtUtc = DateTime.UtcNow,
    };
}
