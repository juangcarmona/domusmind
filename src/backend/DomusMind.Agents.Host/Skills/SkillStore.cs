using System.Security.Cryptography;
using System.Text;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DomusMind.Agents.Host.Skills;

/// <summary>
/// The skill store in the agents database (ADR-0022 decision 9): immutable versions with a digest the store computes, one
/// active version per skill, and an event for every move. The store never executes or interprets stored text and grants
/// nothing: the tool list of a run comes only from the claim.
/// </summary>
internal sealed class SkillStore(IServiceScopeFactory scopes, TimeProvider clock)
{
    private const int MaxNumberRetries = 3;

    public static string DigestOf(string content) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    public static bool IsValidName(string name) =>
        name.Length is > 0 and <= 64 && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');

    /// <summary>The version a run starts with. A name that is not a skill name or has no active version is unavailable.</summary>
    public async Task<SkillVersionView> GetActiveAsync(string skill, CancellationToken cancellationToken = default)
    {
        if (!IsValidName(skill)) throw new SkillUnavailableException("invalid");
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        var row = await (
            from s in db.Skills.AsNoTracking()
            join v in db.SkillVersions.AsNoTracking() on s.ActiveVersionId equals v.Id
            where s.Name == skill && v.State == SkillStates.Active
            select v).SingleOrDefaultAsync(cancellationToken);
        return row is null ? throw new SkillUnavailableException(skill) : ToView(row);
    }

    /// <summary>One stored version by id, or null.</summary>
    public async Task<SkillVersionView?> GetVersionAsync(Guid versionId, CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<AgentsDbContext>().SkillVersions.AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == versionId, cancellationToken);
        return row is null ? null : ToView(row);
    }

    public async Task<bool> WasTransitionAppliedByWorkAsync(
        Guid versionId, Guid itemId, string from, string to, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        return await db.SkillEvents.AsNoTracking().AnyAsync(
            e => e.VersionId == versionId && e.ResultId == itemId && e.FromState == from && e.ToState == to,
            cancellationToken);
    }

    public async Task<SkillVersionView?> GetUnverifiedAttemptAsync(Guid workId, string unchangedState, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        var row = await (from entry in db.SkillEvents.AsNoTracking()
                         join version in db.SkillVersions.AsNoTracking() on entry.VersionId equals version.Id
                         where entry.Id == workId && entry.ResultId == workId
                            && entry.FromState == unchangedState && entry.ToState == unchangedState
                         select version).SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : ToView(row);
    }

    /// <summary>Records a verifier attempt without moving the version. The work id makes notice replay idempotent.</summary>
    public async Task RecordUnverifiedAttemptAsync(SkillVersionView version, Guid workId, Actor verifier, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO skill_events (id, version_id, from_state, to_state, actor_kind, actor_id, at, sha256, result_id)
            VALUES ({workId}, {version.Id}, {version.State}, {version.State},
                {verifier.Kind}, {verifier.Id}, {clock.GetUtcNow()}, {version.Sha256}, {workId})
            ON CONFLICT (id) DO NOTHING
            """, cancellationToken);
    }

    /// <summary>The latest earlier version that was once active and is now retired: the one a post-activation check compares with, or null.</summary>
    public async Task<SkillVersionView?> GetPreviousRetiredAsync(string skill, int beforeNumber, CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<AgentsDbContext>().SkillVersions.AsNoTracking()
            .Where(v => v.Skill == skill && v.State == SkillStates.Retired && v.Number < beforeNumber)
            .OrderByDescending(v => v.Number).FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : ToView(row);
    }

    public async Task<SkillRollbackPoint?> GetRollbackPointAsync(string skill, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        return await (
            from s in db.Skills.AsNoTracking()
            join active in db.SkillVersions.AsNoTracking() on s.ActiveVersionId equals active.Id
            where s.Name == skill && active.State == SkillStates.Active
            let evaluation = db.SkillEvaluations.Where(e => e.VersionId == active.Id && e.Sha256 == active.Sha256 &&
                db.SkillEvents.Any(move => move.VersionId == active.Id && move.ToState == SkillStates.Active &&
                    move.FromState != SkillStates.Active && move.FromState != SkillStates.Retired && move.At >= e.At))
                .OrderByDescending(e => e.At).FirstOrDefault()
            from previous in db.SkillVersions.AsNoTracking()
            where evaluation != null && previous.Id == evaluation.ActiveVersionId && previous.Sha256 == evaluation.ActiveSha256 &&
                previous.Skill == s.Name && previous.State == SkillStates.Retired && previous.Number < active.Number
            select new SkillRollbackPoint(active.Id, previous.Id, previous.Number, previous.Sha256)).SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// The version a replayed proposal already stored: same skill, same digest, same proposer, still proposed or waiting, or active
    /// because the verifier itself activated it. A version a person approved, a rollback restored or the repository seeded is never
    /// matched, so an equal text proposed later is stored as a new version.
    /// </summary>
    public async Task<SkillVersionView?> FindOpenAsync(string skill, string sha256, Actor proposer, CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        var verifier = SkillWork.VerifierActor;
        var row = await db.SkillVersions.AsNoTracking()
            .Where(v => v.Skill == skill && v.Sha256 == sha256 && v.ProposerKind == proposer.Kind && v.ProposerId == proposer.Id
                && (v.State == SkillStates.Proposed || v.State == SkillStates.Waiting
                    || (v.State == SkillStates.Active && !db.SkillEvents.Any(e => e.VersionId == v.Id && e.ToState == SkillStates.Active
                        && e.FromState != SkillStates.Active && (e.ActorKind != verifier.Kind || e.ActorId != verifier.Id)))))
            .OrderBy(v => v.Number).FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : ToView(row);
    }

    /// <summary>Stores a proposed version, inactive. Nothing about the text can activate it or grant anything.</summary>
    public async Task<ProposalOutcome> ProposeAsync(string skill, string format, string content, string summary, Actor proposer, CancellationToken cancellationToken = default)
    {
        if (!IsValidName(skill)) return new ProposalOutcome(null, SkillRefusals.InvalidName);
        if (SkillContentValidator.Validate(format, content) is { } refusal) return new ProposalOutcome(null, refusal);
        if (summary.Length > SkillLimits.MaxSummaryChars) return new ProposalOutcome(null, SkillRefusals.TooLarge);

        for (var attempt = 1; ; attempt++)
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
            if (!await db.Skills.AnyAsync(s => s.Name == skill, cancellationToken)) return new ProposalOutcome(null, SkillRefusals.UnknownSkill);
            var next = (await db.SkillVersions.Where(v => v.Skill == skill).MaxAsync(v => (int?)v.Number, cancellationToken) ?? 0) + 1;
            var row = NewRow(skill, next, format, content, summary, proposer, SkillStates.Proposed);
            db.SkillVersions.Add(row);
            db.SkillEvents.Add(NewEvent(row, null, SkillStates.Proposed, proposer));
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return new ProposalOutcome(ToView(row), null);
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex) && attempt < MaxNumberRetries)
            {
                // Another proposal took the number: read it again and take the next one.
            }
        }
    }

    /// <summary>
    /// Moves one version along the lifecycle. The caller names the exact digest it reviewed; a different digest, an unknown
    /// version or a move outside the lifecycle is refused and nothing changes. Activation retires the current active
    /// version and moves the pointer in the same transaction. When <paramref name="requireActiveVersionId"/> is given, an activation is
    /// refused as stale under the row lock unless that version is still the active one, so two decisions evaluated against the same
    /// version cannot both apply.
    /// </summary>
    public async Task<SkillVersionView> TransitionAsync(
        Guid versionId, string expectedSha256, string to, Actor actor, Guid? requireActiveVersionId = null, CancellationToken cancellationToken = default, Guid? resultId = null)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var version = await db.SkillVersions.SingleOrDefaultAsync(v => v.Id == versionId, cancellationToken)
            ?? throw new SkillTransitionException(SkillTransitionCodes.UnknownVersion, "No such skill version.");
        var skill = await db.Skills.FromSql($"SELECT * FROM skills WHERE name = {version.Skill} FOR UPDATE").SingleAsync(cancellationToken);
        await db.Entry(version).ReloadAsync(cancellationToken);

        if (!string.Equals(version.Sha256, expectedSha256, StringComparison.Ordinal))
            throw new SkillTransitionException(SkillTransitionCodes.DigestMismatch, "The digest is not the digest of the stored version.");
        if (!SkillLifecycle.CanMove(version.State, to))
            throw new SkillTransitionException(SkillTransitionCodes.IllegalMove, $"A version in {version.State} cannot move to {to}.");

        if (to == SkillStates.Active && requireActiveVersionId is { } required && skill.ActiveVersionId != required)
            throw new SkillTransitionException(SkillTransitionCodes.Stale, "The version this change was evaluated against is no longer the active one.");

        if (to == SkillStates.Active && skill.ActiveVersionId is { } currentId && await db.SkillVersions.SingleAsync(v => v.Id == currentId, cancellationToken) is { } current)
        {
            current.State = SkillStates.Retired;
            var retired = NewEvent(current, SkillStates.Active, SkillStates.Retired, actor);
            retired.ResultId = resultId;
            db.SkillEvents.Add(retired);
            await db.SaveChangesAsync(cancellationToken);
        }

        var from = version.State;
        version.State = to;
        var move = NewEvent(version, from, to, actor);
        move.ResultId = resultId;
        db.SkillEvents.Add(move);
        if (to == SkillStates.Active) skill.ActiveVersionId = version.Id;
        else if (from == SkillStates.Active) skill.ActiveVersionId = null;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToView(version);
    }

    /// <summary>Stores the first version of a skill from a repository file, once. A skill that already has a version is never changed here.</summary>
    public async Task<SeedResult> SeedOneAsync(string skill, string format, string content, CancellationToken cancellationToken = default)
    {
        if (!IsValidName(skill)) return new SeedResult(SeedOutcome.Refused, SkillRefusals.InvalidName);
        if (SkillContentValidator.Validate(format, content) is { } refusal) return new SeedResult(SeedOutcome.Refused, refusal);

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        if (await db.Skills.AnyAsync(s => s.Name == skill, cancellationToken)) return await CompareAsync(db, skill, content, cancellationToken);

        var row = NewRow(skill, 1, format, content, "First version from the repository.", Actor.Repository, SkillStates.Active);
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            db.Skills.Add(new SkillRow { Name = skill });
            db.SkillVersions.Add(row);
            db.SkillEvents.Add(NewEvent(row, null, SkillStates.Active, Actor.Repository));
            await db.SaveChangesAsync(cancellationToken);
            (await db.Skills.SingleAsync(s => s.Name == skill, cancellationToken)).ActiveVersionId = row.Id;
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new SeedResult(SeedOutcome.Seeded);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Another host seeded the same skill at the same moment: compare with what it stored.
            await using var again = scopes.CreateAsyncScope();
            return await CompareAsync(again.ServiceProvider.GetRequiredService<AgentsDbContext>(), skill, content, cancellationToken);
        }
    }

    private static async Task<SeedResult> CompareAsync(AgentsDbContext db, string skill, string content, CancellationToken cancellationToken)
    {
        var first = await db.SkillVersions.AsNoTracking().Where(v => v.Skill == skill && v.Number == 1).Select(v => v.Sha256).SingleOrDefaultAsync(cancellationToken);
        return first == DigestOf(content) ? new SeedResult(SeedOutcome.Unchanged) : new SeedResult(SeedOutcome.Differs, "differs_from_stored_first_version");
    }

    private SkillVersionRow NewRow(string skill, int number, string format, string content, string summary, Actor proposer, string state) => new()
    {
        Id = Guid.NewGuid(), Skill = skill, Number = number, Format = format, Content = content, Sha256 = DigestOf(content),
        Summary = summary, ProposerKind = proposer.Kind, ProposerId = proposer.Id, CreatedAt = clock.GetUtcNow(), State = state,
    };

    private SkillEventRow NewEvent(SkillVersionRow version, string? from, string to, Actor actor) => new()
    {
        Id = Guid.NewGuid(), VersionId = version.Id, FromState = from, ToState = to, ActorKind = actor.Kind, ActorId = actor.Id,
        At = clock.GetUtcNow(), Sha256 = version.Sha256,
    };

    private static bool IsUniqueViolation(DbUpdateException ex) => ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static SkillVersionView ToView(SkillVersionRow v) =>
        new(v.Id, v.Skill, v.Number, v.Format, v.Content, v.Sha256, v.State, v.ProposerKind, v.ProposerId, v.Summary);
}
