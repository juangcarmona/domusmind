using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>The notice as the operator reads it. It holds codes and identifiers, never skill text.</summary>
internal sealed record OperatorNoticeResponse(
    Guid Id, string Kind, string Skill, Guid VersionId, string Digest, string Audience, string Reach, IReadOnlyList<string> Reasons, DateTimeOffset At);

/// <summary>The store of operator notices. A notice is written once per kind, version and digest.</summary>
internal sealed class OperatorNotices(PlatformDbContext db, TimeProvider clock)
{
    public async Task WriteAsync(string kind, string skill, Guid versionId, string digest, string reach, IReadOnlyList<string> reasons, CancellationToken cancellationToken)
    {
        if (await db.OperatorNotices.AnyAsync(n => n.Kind == kind && n.VersionId == versionId && n.Sha256 == digest, cancellationToken)) return;
        db.OperatorNotices.Add(new OperatorNotice
        {
            Id = Guid.NewGuid(), Kind = kind, Skill = skill, VersionId = versionId, Sha256 = digest, Audience = kind is OperatorNoticeKinds.SkillRolledBack or OperatorNoticeKinds.SkillUnverified or OperatorNoticeKinds.SkillPostCheckUnverified
                ? ReachAudience.Operator : ReachAudience.Of(reasons),
            Reach = reach, Reasons = string.Join(',', reasons), CreatedAt = clock.GetUtcNow(),
        });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A repeated write of the same notice raced with this one: the notice exists once, which is all that is asked.
        }
    }

    /// <summary>The waiting notice the core recorded for this version, or null. It is the core's record of what may be decided.</summary>
    public Task<OperatorNotice?> FindWaitingAsync(Guid versionId, CancellationToken cancellationToken) =>
        db.OperatorNotices.AsNoTracking().Where(n => n.Kind == OperatorNoticeKinds.SkillWaiting && n.VersionId == versionId)
            .OrderBy(n => n.CreatedAt).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<OperatorNoticeResponse>> ListAsync(int limit, CancellationToken cancellationToken) =>
        [.. (await db.OperatorNotices.AsNoTracking().OrderByDescending(n => n.CreatedAt).Take(limit).ToListAsync(cancellationToken))
            .Select(n => new OperatorNoticeResponse(
                n.Id, n.Kind, n.Skill, n.VersionId, n.Sha256, n.Audience, n.Reach,
                n.Reasons.Length == 0 ? [] : n.Reasons.Split(','), n.CreatedAt))];
}
