using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramPairingPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task AccessRevokedDuringExternalMembershipChecksCannotVerifyTheAudience()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair(); var binding = await f.Bind(f.ManagerId);
        f.Stream.Snapshot = new(true, 1);
        f.Bot.DuringCount = async () =>
        {
            await using var db = f.Open();
            db.UserFamilyAccesses.Remove(await db.UserFamilyAccesses.SingleAsync(x => x.UserId == f.ManagerId));
            await db.SaveFamiliesAsync();
            await db.SaveChangesAsync();
        };
        var result = await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        Assert.Equal("Paused", result.State);
        Assert.Equal("authorization_revoked", result.Reason);
    }

    [TelegramPostgreSqlFact]
    public async Task LinkingRequiresOwnOriginalGroupProofAndExplicitOwnConfirmation()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var pair = await f.Pair();
        Assert.Equal("Draft", pair.State);
        var proof = await f.Send(new BeginTelegramIdentityCommand(f.FamilyId, f.ManagerId));
        await using (var db = f.Open())
        {
            var stored = await db.Set<TelegramBindingChallengeRecord>().SingleAsync();
            Assert.DoesNotContain(proof.Instruction.Split(' ')[^1], stored.NonceHash);
            Assert.Equal(64, stored.NonceHash.Length);
        }
        await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(
            new ConfirmTelegramIdentityCommand(f.FamilyId, f.ManagerId, proof.ChallengeId)));
        Assert.True(await f.Send(TelegramDatabaseFixture.Observation(proof)));
        await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(
            new ConfirmTelegramIdentityCommand(f.FamilyId, f.MemberId, proof.ChallengeId)));
        var confirmed = await f.Send(new ConfirmTelegramIdentityCommand(f.FamilyId, f.ManagerId, proof.ChallengeId));
        Assert.Equal("Bound", confirmed.State);
        await using var restarted = f.Open();
        var binding = await restarted.Set<TelegramIdentityBindingRecord>().SingleAsync();
        Assert.Equal(f.ManagerPersonId, binding.PersonId);
        Assert.Equal(TelegramDatabaseFixture.HumanId, binding.TelegramUserId);
        Assert.Empty(await restarted.Set<TelegramBindingChallengeRecord>().ToListAsync());
        Assert.Equal("Paused", (await restarted.Set<TelegramPairingRecord>().SingleAsync()).State);
        Assert.Empty(await restarted.EventLog.ToListAsync());
        Assert.Equal(2, (await restarted.Families.Include(x => x.Members).SingleAsync()).Members.Count);
        Assert.Equal(2, await restarted.AuthUsers.CountAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task WrongHouseholdAndNonManagerCannotCreatePairing()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Send(new PairTelegramGroupCommand(
            Guid.NewGuid(), f.ManagerId, TelegramDatabaseFixture.ChatId.ToString())));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Send(new PairTelegramGroupCommand(
            f.FamilyId, f.MemberId, TelegramDatabaseFixture.ChatId.ToString())));
        f.Bot.IsPublic = true;
        await Assert.ThrowsAsync<TelegramOperationException>(() => f.Pair());
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramPairingRecord>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task ConcurrentOriginalUpdatesConsumeTheChallengeOnceInPostgreSql()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        var proof = await f.Send(new BeginTelegramIdentityCommand(f.FamilyId, f.ManagerId));
        f.Bot.Barrier = new AsyncObservationBarrier();
        var outcomes = await Task.WhenAll(f.Send(TelegramDatabaseFixture.Observation(proof, updateId: 101)),
            f.Send(TelegramDatabaseFixture.Observation(proof, updateId: 102)));
        Assert.Single(outcomes, x => x);
        f.Bot.Barrier = null;
        await using var db = f.Open();
        var stored = await db.Set<TelegramBindingChallengeRecord>().SingleAsync();
        Assert.Equal(2, stored.Revision);
        Assert.Contains(stored.ObservedUpdateId!.Value, new long[] { 101, 102 });
        Assert.True(await f.Send(TelegramDatabaseFixture.Observation(proof, updateId: stored.ObservedUpdateId.Value)));
        Assert.False(await f.Send(TelegramDatabaseFixture.Observation(proof, updateId: 103)));
    }

    [TelegramPostgreSqlFact]
    public async Task ExpiredForwardedAnonymousAndBotProofsCannotBind()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        var proof = await f.Send(new BeginTelegramIdentityCommand(f.FamilyId, f.ManagerId));
        var observation = TelegramDatabaseFixture.Observation(proof);
        Assert.False(await f.Send(observation with { IsBot = true }));
        Assert.False(await f.Send(observation with { IsForwarded = true }));
        Assert.False(await f.Send(observation with { IsAnonymous = true }));
        Assert.False(await f.Send(observation with { IsOriginalText = false }));
        Assert.False(await f.Send(observation with { ChatId = -999 }));
        f.Clock.Now += TimeSpan.FromMinutes(10);
        Assert.False(await f.Send(observation));
        await using var db = f.Open();
        await TelegramIdentityRetention.PurgeAsync(db, f.Clock.GetUtcNow().UtcDateTime, default);
        Assert.Empty(await db.Set<TelegramBindingChallengeRecord>().ToListAsync());
        Assert.Empty(await db.Set<TelegramIdentityBindingRecord>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task RosterNeedsRealStreamEvidenceAndOutsiderMismatchPausesPersistently()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var pair = await f.Pair(); var binding = await f.Bind(f.ManagerId);
        var attestation = new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]);
        Assert.Equal("stream_unverified", (await f.Send(attestation)).Reason);
        f.Stream.Snapshot = new(true, 7);
        Assert.Equal("Verified", (await f.Send(attestation)).State);
        f.Bot.Count = 3;
        await using (var scope = f.Services.CreateAsyncScope())
            Assert.False(await scope.ServiceProvider.GetRequiredService<TelegramAudiencePolicy>().IsSafeAsync(pair.Id, default));
        f.Bot.Count = 2;
        await using (var scope = f.Services.CreateAsyncScope())
            Assert.False(await scope.ServiceProvider.GetRequiredService<TelegramAudiencePolicy>().IsSafeAsync(pair.Id, default));
        Assert.Equal("Verified", (await f.Send(attestation)).State);
        await f.Send(new RevokeTelegramIdentityCommand(f.FamilyId, f.ManagerId));
        await using var db = f.Open();
        Assert.Equal("identity_revoked", (await db.Set<TelegramPairingRecord>().SingleAsync()).Reason);
        Assert.NotNull((await db.Set<TelegramIdentityBindingRecord>().SingleAsync()).RevokedAtUtc);
    }

    [TelegramPostgreSqlFact]
    public async Task DisabledAccountAndRestrictedAbsentAudienceFailClosed()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var pair = await f.Pair(); var binding = await f.Bind(f.ManagerId);
        f.Stream.Snapshot = new(true, 1);
        Assert.Equal("Verified", (await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]))).State);
        f.Bot.RestrictedWithoutMembership = true;
        await using (var scope = f.Services.CreateAsyncScope())
            Assert.False(await scope.ServiceProvider.GetRequiredService<TelegramAudiencePolicy>().IsSafeAsync(pair.Id, default));
        f.Bot.RestrictedWithoutMembership = false;
        Assert.Equal("Verified", (await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]))).State);
        await using (var db = f.Open())
        { (await db.AuthUsers.SingleAsync(x => x.UserId == f.ManagerId)).IsDisabled = true; await db.SaveChangesAsync(); }
        await using (var scope = f.Services.CreateAsyncScope())
            Assert.False(await scope.ServiceProvider.GetRequiredService<TelegramAudiencePolicy>().IsSafeAsync(pair.Id, default));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId)));
    }

    [TelegramPostgreSqlFact]
    public async Task AdminLossAndChangedPollingEpochRequireExplicitReconciliation()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var pair = await f.Pair(); var binding = await f.Bind(f.ManagerId);
        var consent = new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]);
        f.Stream.Snapshot = new(true, 1);
        Assert.Equal("Verified", (await f.Send(consent)).State);
        f.Bot.IsAdmin = false;
        await using (var scope = f.Services.CreateAsyncScope())
            Assert.False(await scope.ServiceProvider.GetRequiredService<TelegramAudiencePolicy>().IsSafeAsync(pair.Id, default));
        f.Bot.IsAdmin = true;
        Assert.Equal("Verified", (await f.Send(consent)).State);
        f.Stream.Snapshot = new(true, 2);
        await using (var scope = f.Services.CreateAsyncScope())
            Assert.False(await scope.ServiceProvider.GetRequiredService<TelegramAudiencePolicy>().IsSafeAsync(pair.Id, default));
        await using var db = f.Open();
        Assert.Equal("stream_changed", (await db.Set<TelegramPairingRecord>().SingleAsync()).Reason);
    }

    [TelegramPostgreSqlFact]
    public async Task ChallengeRateLimitSurvivesNonceExpiryAndCleanup()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair();
        for (var n = 0; n < 5; n++)
        {
            await f.Send(new BeginTelegramIdentityCommand(f.FamilyId, f.ManagerId));
            f.Clock.Now += TimeSpan.FromMinutes(10);
            await using var db = f.Open();
            await TelegramIdentityRetention.PurgeAsync(db, f.Clock.GetUtcNow().UtcDateTime, default);
        }
        var error = await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(
            new BeginTelegramIdentityCommand(f.FamilyId, f.ManagerId)));
        Assert.Equal("challenge_rate_limited", error.Code);
        f.Clock.Now += TimeSpan.FromMinutes(10);
        await f.Send(new BeginTelegramIdentityCommand(f.FamilyId, f.ManagerId));
    }

    [TelegramPostgreSqlFact]
    public async Task DuplicateNumericIdentityIsRejectedAndFailedConfirmationRollsBack()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair(); await f.Bind(f.ManagerId);
        var second = await f.Send(new BeginTelegramIdentityCommand(f.FamilyId, f.MemberId));
        Assert.True(await f.Send(TelegramDatabaseFixture.Observation(second)));
        await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(
            new ConfirmTelegramIdentityCommand(f.FamilyId, f.MemberId, second.ChallengeId)));
        await using var db = f.Open();
        Assert.Single(await db.Set<TelegramIdentityBindingRecord>().ToListAsync());
        Assert.Single(await db.Set<TelegramBindingChallengeRecord>().ToListAsync());
        Assert.Single(await db.Set<TelegramSecurityAuditRecord>().Where(x => x.Action == "identity_confirmed").ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task AtomicPauseFencesStaleAuthorityAndDisconnectExpiresAuditAfterNinetyDays()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var pair = await f.Pair(); await f.Bind(f.ManagerId);
        await using var stale = f.Open();
        var old = await stale.Set<TelegramPairingRecord>().SingleAsync();
        await using (var concurrent = f.Open())
            await new TelegramPairingInvalidator(concurrent).PauseAsync(pair.Id, "membership_changed", default);
        old.State = "Verified"; old.Revision++;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => stale.SaveChangesAsync());
        await f.Send(new DisconnectTelegramGroupCommand(f.FamilyId, f.ManagerId));
        f.Clock.Now += TimeSpan.FromDays(90);
        await using var db = f.Open();
        await TelegramIdentityRetention.PurgeAsync(db, f.Clock.GetUtcNow().UtcDateTime, default);
        Assert.Empty(await db.Set<TelegramSecurityAuditRecord>().ToListAsync());
        Assert.Empty(await db.Set<TelegramIdentityBindingRecord>().ToListAsync());
        Assert.Empty(await db.Set<TelegramPairingRecord>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task OwnRevocationRemovesItsNumericBindingAndAssociatedAuditAtRetentionDeadline()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await f.Pair(); var binding = await f.Bind(f.ManagerId);
        await f.Send(new RevokeTelegramIdentityCommand(f.FamilyId, f.ManagerId));
        f.Clock.Now += TimeSpan.FromDays(90);
        await using var db = f.Open();
        await TelegramIdentityRetention.PurgeAsync(db, f.Clock.GetUtcNow().UtcDateTime, default);
        Assert.Empty(await db.Set<TelegramIdentityBindingRecord>().ToListAsync());
        Assert.Empty(await db.Set<TelegramSecurityAuditRecord>().Where(x => x.BindingId == binding).ToListAsync());
        Assert.Single(await db.Set<TelegramPairingRecord>().ToListAsync());
    }
}
